namespace Bbone.Domain;

public sealed class StockMovement : Entity
{
    public Guid ProductId { get; set; }
    public Guid ActorId { get; set; }
    public int Quantity { get; set; }
    public string Reason { get; set; } = "";
    public Guid? ReferenceId { get; set; }
}
