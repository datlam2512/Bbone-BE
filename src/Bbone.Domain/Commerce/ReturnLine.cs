namespace Bbone.Domain;

public sealed class ReturnLine : Entity
{
    public Guid ReturnRequestId { get; set; }
    public Guid OrderLineId { get; set; }
    public int Quantity { get; set; }
    public int RestockedQuantity { get; set; }
}
