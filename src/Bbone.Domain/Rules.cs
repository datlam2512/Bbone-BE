namespace Bbone.Domain;

public sealed class BusinessException(string code, string message, int status = 400) : Exception(message)
{
    public string Code { get; } = code;
    public int Status { get; } = status;
}

public static class Guard
{
    public static void Against(bool condition, string code, string message, int status = 400)
    {
        if (condition)
        {
            throw new BusinessException(code, message, status);
        }
    }

    public static T Found<T>(T? value)
    where T : class => value ?? throw new BusinessException("NOT_FOUND", "Không tìm thấy dữ liệu.", 404);

    public static string Text(string? value, string field, int max = 200, bool required = true)
    {
        var s = value?.Trim() ?? "";
        Against((required && s.Length == 0) || s.Length > max, "VALIDATION", $"{field} không hợp lệ (tối đa {max} ký tự).");
        return s;
    }

    public static void Version(Entity e, Guid expected) => Against(e.Version != expected, "VERSION_CONFLICT", "Dữ liệu đã thay đổi. Vui lòng tải lại.", 409);

    public static void Money(long amount) => Against(amount < 0 || amount > 1_000_000_000_000, "INVALID_AMOUNT", "Số tiền không hợp lệ.");

    public static void Quantity(int q) => Against(q < 1 || q > 1000, "INVALID_QUANTITY", "Số lượng phải từ 1 đến 1000.");
}

public static class DeliveryRules
{
    public static bool IsTerminal(ShipmentStatus status) => status is ShipmentStatus.Delivered or ShipmentStatus.Returned or ShipmentStatus.Cancelled;

    public static bool CanMove(ShipmentStatus from, ShipmentStatus to) => (from, to) switch
    {
        (ShipmentStatus.NotReady, ShipmentStatus.Ready or ShipmentStatus.Cancelled) => true,
        (ShipmentStatus.Ready, ShipmentStatus.NotReady or ShipmentStatus.HandedOver or ShipmentStatus.Cancelled) => true,
        (ShipmentStatus.HandedOver, ShipmentStatus.InTransit or ShipmentStatus.DeliveryFailed or ShipmentStatus.Returning) => true,
        (ShipmentStatus.InTransit, ShipmentStatus.OutForDelivery or ShipmentStatus.DeliveryFailed or ShipmentStatus.Returning) => true,
        (ShipmentStatus.OutForDelivery, ShipmentStatus.Delivered or ShipmentStatus.DeliveryFailed or ShipmentStatus.Returning) => true,
        (ShipmentStatus.DeliveryFailed, ShipmentStatus.OutForDelivery or ShipmentStatus.InTransit or ShipmentStatus.Returning) => true,
        (ShipmentStatus.Returning, ShipmentStatus.Returned) => true,
        _ => false
    };

    public static void Move(Shipment s, ShipmentStatus next, string reason, string evidence, DateTime now)
    {
        Guard.Against(!CanMove(s.Status, next), "INVALID_TRANSITION", "Không được chuyển trạng thái giao hàng này.", 409);
        Guard.Against(
            next is ShipmentStatus.DeliveryFailed or ShipmentStatus.Cancelled or ShipmentStatus.Returning
            && string.IsNullOrWhiteSpace(reason),
            "REASON_REQUIRED",
            "Cần lý do xử lý."
        );
        Guard.Against(
            next is ShipmentStatus.Delivered or ShipmentStatus.Returned && string.IsNullOrWhiteSpace(evidence),
            "EVIDENCE_REQUIRED",
            "Cần tham chiếu chứng từ giao hoặc nhận hàng."
        );
        if (next == ShipmentStatus.OutForDelivery)
        {
            s.Attempts++;
        }

        if (next == ShipmentStatus.HandedOver)
        {
            s.HandedOverAt = now;
        }

        if (next == ShipmentStatus.Delivered)
        {
            s.DeliveredAt = now;
        }

        s.FailureReason = next == ShipmentStatus.DeliveryFailed ? reason : s.FailureReason;
        s.Status = next;
        s.Terminal = IsTerminal(next);
    }
}

public static class AppointmentRules
{
    public static bool CanMove(AppointmentStatus from, AppointmentStatus to) => (from, to) switch
    {
        (AppointmentStatus.Confirmed, AppointmentStatus.CheckedIn or AppointmentStatus.Cancelled or AppointmentStatus.NoShow) => true,
        (AppointmentStatus.CheckedIn, AppointmentStatus.InProgress or AppointmentStatus.Cancelled) => true,
        (AppointmentStatus.InProgress, AppointmentStatus.Completed) => true,
        _ => false
    };
}
