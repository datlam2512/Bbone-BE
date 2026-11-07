namespace Bbone.Domain;

public sealed class Coupon : Entity
{
    public string Code { get; set; } = "";
    public long Discount { get; set; }
    public long MinimumSubtotal { get; set; }
    public int Limit { get; set; }
    public int Used { get; set; }
    public DateTime ExpiresAt { get; set; }
    public bool Active { get; set; } = true;
}
