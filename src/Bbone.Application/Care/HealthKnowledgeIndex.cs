using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Bbone.Application;

public sealed class HealthKnowledgeOptions
{
    public int TopK { get; set; } = 3;
    /// <summary>Cosine similarity below this is treated as unrelated (tuned for embeddinggemma).</summary>
    public double MinScore { get; set; } = 0.45;
    /// <summary>Drop hits that trail the best hit by more than this, so weak matches do not dilute the prompt.</summary>
    public double MaxGapFromBest { get; set; } = 0.08;
    public TimeSpan RefreshInterval { get; set; } = TimeSpan.FromMinutes(10);
    public int EmbedBatchSize { get; set; } = 16;
    public int QueryCacheSize { get; set; } = 512;
}

/// <summary>
/// In-memory vector index (a few hundred chunks at most, so brute-force cosine is faster than any external store).
/// Singleton: vectors are reused across requests and only new or edited chunks are re-embedded.
/// </summary>
public sealed class HealthKnowledgeIndex(HealthKnowledgeOptions options)
{
    sealed record Entry(KnowledgeChunk Chunk, float[] Vector);

    readonly SemaphoreSlim rebuild = new(1, 1);
    readonly ConcurrentDictionary<string, float[]> vectorsByHash = new();
    readonly ConcurrentDictionary<string, float[]> queryCache = new();
    volatile Entry[] entries = [];
    DateTime builtAt = DateTime.MinValue;

    public int Count => entries.Length;

    public async Task EnsureFreshAsync(ITextEmbedder embedder, Func<CancellationToken, Task<IReadOnlyList<KnowledgeChunk>>> loadChunks,
        CancellationToken cancellationToken, bool force = false)
    {
        if (!force && entries.Length > 0 && DateTime.UtcNow - builtAt < options.RefreshInterval) return;
        await rebuild.WaitAsync(cancellationToken);
        try
        {
            if (!force && entries.Length > 0 && DateTime.UtcNow - builtAt < options.RefreshInterval) return;
            var chunks = await loadChunks(cancellationToken);
            var missing = chunks.Where(c => !vectorsByHash.ContainsKey(Hash(c))).ToList();
            foreach (var batch in missing.Chunk(options.EmbedBatchSize))
            {
                var vectors = await embedder.EmbedDocumentsAsync(batch, cancellationToken);
                for (var i = 0; i < batch.Length && i < vectors.Length; i++)
                    vectorsByHash[Hash(batch[i])] = Normalize(vectors[i]);
            }
            var live = chunks.Select(c => (Chunk: c, Hash: Hash(c))).ToList();
            entries = live.Where(x => vectorsByHash.ContainsKey(x.Hash)).Select(x => new Entry(x.Chunk, vectorsByHash[x.Hash])).ToArray();
            // Forget vectors of deleted or edited chunks so memory stays bounded by the live corpus.
            var keep = live.Select(x => x.Hash).ToHashSet();
            foreach (var stale in vectorsByHash.Keys.Where(k => !keep.Contains(k))) vectorsByHash.TryRemove(stale, out _);
            builtAt = DateTime.UtcNow;
        }
        finally
        {
            rebuild.Release();
        }
    }

    public async Task<IReadOnlyList<KnowledgeHit>> SearchAsync(ITextEmbedder embedder, string query, CancellationToken cancellationToken)
    {
        var snapshot = entries;
        if (snapshot.Length == 0 || string.IsNullOrWhiteSpace(query)) return [];
        var key = HealthAssistantSafety.Normalize(query).Trim();
        if (!queryCache.TryGetValue(key, out var vector))
        {
            vector = Normalize(await embedder.EmbedQueryAsync(query, cancellationToken));
            if (queryCache.Count >= options.QueryCacheSize) queryCache.Clear();
            queryCache[key] = vector;
        }
        if (vector.Length == 0) return [];
        var ranked = snapshot
            .Where(e => e.Vector.Length == vector.Length)
            .Select(e => new KnowledgeHit(e.Chunk, Dot(e.Vector, vector)))
            .Where(h => h.Score >= options.MinScore)
            .OrderByDescending(h => h.Score)
            .ToList();
        if (ranked.Count == 0) return [];
        var best = ranked[0].Score;
        return ranked.Where(h => best - h.Score <= options.MaxGapFromBest).Take(options.TopK).ToList();
    }

    static string Hash(KnowledgeChunk chunk) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(chunk.Title + "\n" + chunk.Text)));

    static float[] Normalize(float[] vector)
    {
        double sum = 0;
        foreach (var v in vector) sum += v * v;
        if (sum == 0) return vector;
        var length = (float)Math.Sqrt(sum);
        return vector.Select(v => v / length).ToArray();
    }

    static double Dot(float[] a, float[] b)
    {
        double sum = 0;
        for (var i = 0; i < a.Length; i++) sum += a[i] * b[i];
        return sum;
    }
}

/// <summary>Per-request retrieval: built-in NHS summaries plus published articles. Failures degrade to "no references".</summary>
public sealed class HealthKnowledgeRetriever(ITextEmbedder embedder, HealthKnowledgeIndex index, IBboneDb database,
    ILogger<HealthKnowledgeRetriever> logger) : IHealthKnowledge
{
    // Retrieval is optional context: it must never push the whole reply past the web client's 60 s timeout.
    // Batches embedded before the budget runs out are kept, so a slow first build finishes over later requests.
    static readonly TimeSpan RetrievalBudget = TimeSpan.FromSeconds(10);

    public async Task<IReadOnlyList<KnowledgeHit>> SearchAsync(string query, CancellationToken cancellationToken)
    {
        if (!embedder.Available) return [];
        try
        {
            using var budget = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            budget.CancelAfter(RetrievalBudget);
            await index.EnsureFreshAsync(embedder, LoadAsync, budget.Token);
            return await index.SearchAsync(embedder, query, budget.Token);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            // The chat still answers from its fixed rules; it just has no references this time.
            logger.LogWarning("Health knowledge retrieval skipped ({Chunks} chunks indexed): {Error}", index.Count, ex.GetType().Name);
            return [];
        }
    }

    public Task WarmUpAsync(CancellationToken cancellationToken) =>
        embedder.Available ? index.EnsureFreshAsync(embedder, LoadAsync, cancellationToken, force: true) : Task.CompletedTask;

    async Task<IReadOnlyList<KnowledgeChunk>> LoadAsync(CancellationToken cancellationToken)
    {
        var articles = await database.Articles.AsNoTracking()
            .Where(a => a.Published)
            .OrderBy(a => a.Slug)
            .Select(a => new { a.Slug, a.Title, a.Category, a.Content })
            .Take(500)
            .ToListAsync(cancellationToken);
        return HealthKnowledge.BuiltIn
            .Concat(articles.SelectMany(a => HealthKnowledge.Chunk("article:" + a.Slug, a.Title, a.Content, "/kien-thuc/" + a.Slug, a.Category)))
            .ToList();
    }
}
