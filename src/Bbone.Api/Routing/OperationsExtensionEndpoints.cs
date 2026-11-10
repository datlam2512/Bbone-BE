using System.Text;
using Bbone.Application;

namespace Bbone.Api.Routing;

public static class OperationsExtensionEndpoints
{
    public static void Map(RouteGroupBuilder api)
    {
        var policy = api.MapGroup("/admin/runtime-policy").RequireAuthorization(ApiPolicies.Admin).WithTags("Admin / Configuration");
        policy.MapGet("/", (BusinessPolicyService service, CancellationToken cancellationToken) => service.AdminViewAsync(cancellationToken));
        policy.MapPut("/", (PolicyInput request, BusinessPolicyService service, CancellationToken cancellationToken) => service.SaveAsync(request, cancellationToken));
        api.MapGet("/admin/reports/period", (DateTime from, DateTime to, Guid? clinicId, Guid? serviceId, Guid? doctorId, ReportingService service, CancellationToken cancellationToken) =>
            service.GetAsync(from, to, clinicId, cancellationToken, serviceId, doctorId)).RequireAuthorization(ApiPolicies.Reporting).WithTags("Reports");
        api.MapGet("/admin/reports/period.csv", async (DateTime from, DateTime to, Guid? clinicId, Guid? serviceId, Guid? doctorId, ReportingService service, CancellationToken cancellationToken) =>
            Results.File(Encoding.UTF8.GetBytes(ReportingService.Csv(await service.GetAsync(from, to, clinicId, cancellationToken, serviceId, doctorId))),
                "text/csv; charset=utf-8", "bbone-period.csv")).RequireAuthorization(ApiPolicies.Reporting, ApiPolicies.Export).WithTags("Reports");
    }
}

