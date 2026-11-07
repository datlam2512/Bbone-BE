namespace Bbone.Application;
/// <summary>Central limits prevent unbounded database reads from list endpoints.</summary>
public sealed record PageRequest(int Page = 1, int Size = 20)
{
    public int Number => Math.Clamp(Page, 1, 10_000);
    public int Limit => Math.Clamp(Size, 1, 100);
    public int Offset => (Number - 1) * Limit;
}

public sealed record Paged<T>(IReadOnlyList<T> Items, int Total, int Page, int Size);
