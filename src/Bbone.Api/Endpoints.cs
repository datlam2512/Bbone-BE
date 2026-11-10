using Bbone.Api.Routing;

namespace Bbone.Api;

public static class Endpoints
{
    public static void MapBbone(this WebApplication app)
    {
        var api = app.MapGroup("/api/v1").AddEndpointFilter<RequestValidationFilter>();
        OperationsExtensionEndpoints.Map(api);
        SchedulingEndpoints.Map(api);
        DiscoveryEndpoints.Map(api);
        ReturnsEndpoints.Map(api);
        AccountSecurityEndpoints.Map(api);
        PublishingEndpoints.Map(api);
        PrivateAttachmentEndpoints.Map(api);
        PublicImageEndpoints.Map(api);
        PublicImageEndpoints.MapFiles(app);
        PrescriptionEndpoints.Map(api);
        HomeEndpoints.Map(api);
        IdentityEndpoints.Map(api);
        BrowserSessionEndpoints.Map(api);
        ExternalIdentityEndpoints.Map(api);
        AccountEndpoints.Map(api);
        ClinicEndpoints.Map(api);
        CatalogEndpoints.Map(api);
        ContentEndpoints.Map(api);
        ScreeningEndpoints.Map(api);
        BookingEndpoints.Map(api);
        CartEndpoints.Map(api);
        OrderEndpoints.Map(api);
        PaymentEndpoints.Map(api);
        DeliveryEndpoints.Map(api);
        StaffEndpoints.Map(api);
        AdminIdentityEndpoints.Map(api);
        AdminCatalogEndpoints.Map(api);
        AdminCommerceEndpoints.Map(api);
        AdminDeliveryEndpoints.Map(api);
        AdminContentEndpoints.Map(api);
        AdminOperationsEndpoints.Map(api);
        WebhookEndpoints.Map(api);
    }
}





