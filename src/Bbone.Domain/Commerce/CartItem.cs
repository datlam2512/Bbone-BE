namespace Bbone.Domain;

public sealed class CartItem : Entity
{
    public Guid UserId { get; set; }
    public Guid ProductId { get; set; }
    public int Quantity { get; set; }
}
