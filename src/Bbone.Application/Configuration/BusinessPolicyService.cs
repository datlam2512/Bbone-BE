using System.Text.Json;
using Bbone.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Bbone.Application;

public sealed record RuntimePolicy(int HoldMinutes, int PaymentMinutes, int CancellationCutoffHours, long ShippingFee, string Version);
public sealed record PolicyInput(int HoldMinutes, int PaymentMinutes, int CancellationCutoffHours, long ShippingFee, string Reason, Guid? Version);

public sealed class BusinessPolicyService(IBboneDb database, ApplicationOperations operations, IOptions<BusinessOptions> defaults)
{
    private RuntimePolicy? cached;

    public async Task<RuntimePolicy> GetAsync(CancellationToken cancellationToken)
    {
        if (cached != null) return cached;
        var setting = await database.BusinessSettings.AsNoTracking().SingleOrDefaultAsync(x => x.Key == "RuntimePolicy", cancellationToken);
        if (setting != null) return cached = JsonSerializer.Deserialize<RuntimePolicy>(setting.Value)!;
        var options = defaults.Value;
        return cached = new(options.HoldMinutes, options.PaymentMinutes, options.CancellationCutoffHours, options.ShippingFee, "default-v1");
    }

    public async Task<object> AdminViewAsync(CancellationToken cancellationToken)
    {
        var policy = await GetAsync(cancellationToken);
        var setting = await database.BusinessSettings.AsNoTracking().SingleOrDefaultAsync(x => x.Key == "RuntimePolicy", cancellationToken);
        return new { policy.HoldMinutes, policy.PaymentMinutes, policy.CancellationCutoffHours, policy.ShippingFee,
            policy.Version, concurrencyVersion = setting?.Version };
    }

    public async Task<BusinessSetting> SaveAsync(PolicyInput request, CancellationToken cancellationToken)
    {
        Guard.Against(request.HoldMinutes is < 1 or > 60 || request.PaymentMinutes is < 1 or > 1440 ||
            request.CancellationCutoffHours is < 0 or > 720, "INVALID_POLICY", "Giới hạn thời gian không hợp lệ.");
        Guard.Money(request.ShippingFee);
        var setting = await database.BusinessSettings.SingleOrDefaultAsync(x => x.Key == "RuntimePolicy", cancellationToken);
        if (setting == null) { setting = new BusinessSetting { Key = "RuntimePolicy" }; database.BusinessSettings.Add(setting); }
        else Guard.Version(setting, request.Version ?? Guid.Empty);
        setting.Reason = Guard.Text(request.Reason, "Lý do", 1000);
        var revision = Guid.NewGuid().ToString("N");
        setting.Value = JsonSerializer.Serialize(new RuntimePolicy(request.HoldMinutes, request.PaymentMinutes,
            request.CancellationCutoffHours, request.ShippingFee, revision));
        cached = null;
        // Immutable audit records retain each previous JSON version without storing secrets.
        operations.RecordAudit("RuntimePolicyChanged", setting, setting.Value);
        await database.SaveChangesAsync(cancellationToken);
        return setting;
    }
}

