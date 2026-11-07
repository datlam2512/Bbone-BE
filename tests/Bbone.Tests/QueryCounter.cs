using System.Collections.Concurrent;
using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Bbone.Tests;

public sealed class QueryCounter : DbCommandInterceptor
{
    private readonly ConcurrentQueue<string> queries = new();
    private bool enabled;
    public IReadOnlyList<string> Queries => queries.ToArray();

    public void Start()
    {
        queries.Clear();
        enabled = true;
    }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default
    )
    {
        if (enabled)
        {
            queries.Enqueue(command.CommandText);
        }

        return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
    }
}
