namespace Bbone.Domain;

public enum OrderStatus
{
    PendingPayment,
    Confirmed,
    Processing,
    Shipped,
    Delivered,
    Completed,
    Cancelled,
    PendingConfirmation
}
