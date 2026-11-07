using Bbone.Application;
using Bbone.Infrastructure.Background;
using Bbone.Infrastructure.Integrations;

namespace Bbone.Api.Hosting;

public static class IntegrationRegistration
{
    public static void AddIntegrationServices(this WebApplicationBuilder builder)
    {
        var paymentMode = builder.Configuration["Payments:Mode"] ?? "Disabled";
        if (paymentMode == "VietQrSimulation")
        {
            if (!builder.Environment.IsDevelopment() && !builder.Environment.IsEnvironment("Testing"))
            {
                throw new InvalidOperationException("VietQR simulation must never run in Production.");
            }

            builder.Services.AddSingleton<IExternalPayments, VietQrSimulation>();
        }
        else if (paymentMode == "Disabled")
        {
            builder.Services.AddSingleton<IExternalPayments, DisabledPayments>();
        }
        else
        {
            throw new InvalidOperationException("Unsupported Payments:Mode.");
        }

        builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection("Smtp"));
        builder.Services.AddScoped<IMessageTransport, SmtpMessageTransport>();
        if (!builder.Environment.IsEnvironment("Testing"))
        {
            builder.Services.AddHostedService<MaintenanceWorker>();
        }
    }
}
