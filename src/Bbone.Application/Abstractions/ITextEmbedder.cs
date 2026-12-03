namespace Bbone.Application;

/// <summary>Turns text into vectors for retrieval. Model-specific prompt prefixes belong to the implementation.</summary>
public interface ITextEmbedder
{
    bool Available { get; }

    Task<float[]> EmbedQueryAsync(string query, CancellationToken cancellationToken);

    Task<float[][]> EmbedDocumentsAsync(IReadOnlyList<KnowledgeChunk> documents, CancellationToken cancellationToken);
}

public sealed class DisabledTextEmbedder : ITextEmbedder
{
    public bool Available => false;
    public Task<float[]> EmbedQueryAsync(string query, CancellationToken cancellationToken) => Task.FromResult(Array.Empty<float>());
    public Task<float[][]> EmbedDocumentsAsync(IReadOnlyList<KnowledgeChunk> documents, CancellationToken cancellationToken) =>
        Task.FromResult(Array.Empty<float[]>());
}
