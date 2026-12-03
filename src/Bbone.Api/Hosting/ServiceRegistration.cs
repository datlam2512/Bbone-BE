using System.Text.Json.Serialization;
using Bbone.Api.Documentation;
using Bbone.Application;

namespace Bbone.Api.Hosting;

public static class ServiceRegistration
{
    /// <summary>Đăng ký theo trách nhiệm; thứ tự middleware được định nghĩa riêng trong PipelineConfiguration.</summary>

    public static WebApplicationBuilder AddBboneServices(this WebApplicationBuilder builder)
    {
        ConfigureApiDefaults(builder);
        builder.AddDataProtectionServices();
        builder.AddDatabaseServices();
        builder.AddIdentityServices();
        RegisterApplicationServices(builder.Services);
        builder.AddIntegrationServices();
        builder.AddApiAccessServices();
        builder.Services.AddBboneOpenApi();
        builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database");
        return builder;
    }

    private static void ConfigureApiDefaults(WebApplicationBuilder builder)
    {
        builder.Logging.ClearProviders();
        builder.Logging.AddJsonConsole();
        builder.Services.AddProblemDetails();
        builder.Services.AddHttpClient();
        builder.Services.AddExceptionHandler<ApiExceptionHandler>();
        builder.Services.ConfigureHttpJsonOptions(o =>
            {
                o.SerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
                o.SerializerOptions.MaxDepth = 32;
            });
        builder.Services.Configure<Microsoft.AspNetCore.Http.Json.JsonOptions>(o => o.SerializerOptions.PropertyNameCaseInsensitive = true);
        builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 1_048_576);
    }

    private static void RegisterApplicationServices(IServiceCollection services)
    {
        services.AddScoped<BusinessPolicyService>();
        services.AddScoped<ReportingService>();
        services.AddScoped<StaffWorkService>();
        services.AddScoped<SchedulingService>();
        services.AddScoped<DiscoveryService>();
        services.AddScoped<ReturnsService>();
        services.AddScoped<StockBatchService>();
        services.AddScoped<PrivateAttachmentService>();
        services.AddScoped<Bbone.Api.Media.PublicImageStore>();
        services.AddScoped<Bbone.Api.Media.PublicImageLibrary>();
        services.AddScoped<AccountSecurityService>();
        services.AddScoped<NotificationSettingsService>();
        services.AddScoped<PublishingService>();
        services.AddScoped<AnonymousScreeningService>();
        services.AddScoped<ApplicationOperations>();
        services.AddScoped<HomeOverviewQueries>();
        services.AddScoped<PatientDirectoryQueries>();
        services.AddScoped<AdminReadQueries>();
        services.AddScoped<StaffInvitationService>();
        services.AddScoped<ExternalLoginService>();
        services.AddScoped<IdentityService>();
        services.AddScoped<AccountService>();
        services.AddScoped<ClinicProfileService>();
        services.AddScoped<ManualRefundService>();
        services.AddScoped<RefundDestinationService>();
        services.AddScoped<ScheduledPriceService>();
        services.AddScoped<ScreeningRecommendationsService>();
        services.AddScoped<CatalogService>();
        services.AddScoped<DirectoryService>();
        services.AddScoped<BookingService>();
        services.AddScoped<CommerceService>();
        services.AddScoped<DeliveryService>();
        services.AddScoped<PrescriptionService>();
        services.AddScoped<CareService>();
        services.AddScoped<SymptomCheckService>();
        services.AddScoped<HealthAssistantService>();
        services.AddScoped<AdminService>();
    }
}









