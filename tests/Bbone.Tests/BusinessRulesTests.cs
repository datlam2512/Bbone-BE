using Bbone.Domain;
using Bbone.Infrastructure.Security;

namespace Bbone.Tests;

public sealed class BusinessRulesTests
{
    [Theory]
    [InlineData(ShipmentStatus.NotReady, ShipmentStatus.Delivered, false)]
    [InlineData(ShipmentStatus.Ready, ShipmentStatus.HandedOver, true)]
    [InlineData(ShipmentStatus.HandedOver, ShipmentStatus.Cancelled, false)]
    [InlineData(ShipmentStatus.OutForDelivery, ShipmentStatus.DeliveryFailed, true)]
    [InlineData(ShipmentStatus.DeliveryFailed, ShipmentStatus.OutForDelivery, true)]
    [InlineData(ShipmentStatus.Returning, ShipmentStatus.Returned, true)]
    [InlineData(ShipmentStatus.Delivered, ShipmentStatus.InTransit, false)]
    public void Delivery_transitions_are_explicit(ShipmentStatus from, ShipmentStatus to, bool expected) => Assert.Equal(expected, DeliveryRules.CanMove(from, to));

    [Fact]
    public void Delivery_success_requires_evidence()
    {
        var s = new Shipment
        {
            Status = ShipmentStatus.OutForDelivery
        };
        Assert.Throws<BusinessException>(() => DeliveryRules.Move(s, ShipmentStatus.Delivered, "", "", DateTime.UtcNow));
    }

    [Fact]
    public void Failure_requires_reason()
    {
        var s = new Shipment
        {
            Status = ShipmentStatus.OutForDelivery
        };
        Assert.Throws<BusinessException>(() => DeliveryRules.Move(s, ShipmentStatus.DeliveryFailed, "", "", DateTime.UtcNow));
    }

    [Fact]
    public void Retrying_delivery_counts_attempts()
    {
        var s = new Shipment
        {
            Status = ShipmentStatus.InTransit
        };
        DeliveryRules.Move(s, ShipmentStatus.OutForDelivery, "", "", DateTime.UtcNow);
        DeliveryRules.Move(s, ShipmentStatus.DeliveryFailed, "RecipientAbsent", "", DateTime.UtcNow);
        DeliveryRules.Move(s, ShipmentStatus.OutForDelivery, "", "", DateTime.UtcNow);
        Assert.Equal(2, s.Attempts);
    }

    [Fact]
    public void Totp_matches_RFC6238_test_vector()
    {
        var t = new Totp();
        Assert.True(t.Verify("GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ", "287082", DateTimeOffset.FromUnixTimeSeconds(59)));
        Assert.False(t.Verify("GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ", "287083", DateTimeOffset.FromUnixTimeSeconds(59)));
    }

    [Fact]
    public void In_progress_appointment_cannot_be_cancelled() => Assert.False(AppointmentRules.CanMove(AppointmentStatus.InProgress, AppointmentStatus.Cancelled));
}
