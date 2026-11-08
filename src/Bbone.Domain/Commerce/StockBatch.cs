namespace Bbone.Domain;

public sealed class StockBatch : Entity
{
    public Guid ProductId { get; set; }
    public string LotNumber { get; set; } = "";
    public DateOnly ExpiresOn { get; set; }
    public int Quantity { get; set; }
    public int Reserved { get; set; }
    public bool Quarantined { get; set; }
}
