namespace Bbone.Domain;

public enum PaymentStatus
{
    Unpaid,
    Pending,
    Paid,
    Failed,
    Expired,
    PartiallyRefunded,
    Refunded
}
