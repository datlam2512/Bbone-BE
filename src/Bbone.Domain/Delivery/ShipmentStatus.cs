namespace Bbone.Domain;

public enum ShipmentStatus
{
    NotReady,
    Ready,
    HandedOver,
    InTransit,
    OutForDelivery,
    Delivered,
    DeliveryFailed,
    Returning,
    Returned,
    Cancelled
}
