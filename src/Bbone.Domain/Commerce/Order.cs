namespace Bbone.Domain;

public sealed class Order : Entity
{
    // Cancellation approval is separate from fulfillment and payment states.
    public bool CancellationPending { get; set; }
    public string CancellationReason { get; set; } = "";
    public string CancellationDecisionReason { get; set; } = "";
    public DateTime? CancellationRequestedAt { get; set; }
    public Guid? CancellationReviewedBy { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string Code { get; set; } = "";
    public Guid UserId { get; set; }
    public string Recipient { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Address { get; set; } = "";
    public long Subtotal { get; set; }
    public long Discount { get; set; }
    public long ShippingFee { get; set; }
    public long Total { get; set; }
    public string Method { get; set; } = "COD";
    public OrderStatus Status { get; set; }
    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Unpaid;
    public DateTime? ExpiresAt { get; set; }
    public bool InventoryReleased { get; set; }
    public bool InventoryCommitted { get; set; }
    public Guid? CouponId { get; set; }
    public string PolicyVersion { get; set; } = "commerce-v1";
}

