namespace Bbone.Domain;

public sealed class BatchAllocation : Entity
{
    public Guid StockBatchId { get; set; }
    public Guid OrderId { get; set; }
    public int Quantity { get; set; }
    public bool Committed { get; set; }
    public bool Restocked { get; set; }
    public bool Released { get; set; }
}

