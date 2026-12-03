using Bbone.Application;
using Bbone.Infrastructure.Background;
using Bbone.Infrastructure.Integrations;

namespace Bbone.Api.Hosting;

public static class IntegrationRegistration
{
    public static void AddIntegrationServices(this WebApplicationBuilder builder)
    {
        builder.Services.Configure<ExternalIdentityOptions>(builder.Configuration.GetSection("ExternalIdentity"));
        builder.Services.AddSingleton<IExternalIdentityVerifier, ExternalIdentityVerifier>();
        builder.Services.Configure<PrescriptionSigningOptions>(builder.Configuration.GetSection("PrescriptionSigning"));
        builder.Services.AddScoped<IPrescriptionSigner, CertificatePrescriptionSigner>();
        builder.Services.Configure<ClamAvOptions>(builder.Configuration.GetSection("ClamAv"));
        builder.Services.Configure<FileStorageOptions>(o => o.Root = Path.Combine(builder.Environment.ContentRootPath, ".data", "private-evidence"));
        builder.Services.AddScoped<IFileScanner, ClamAvScanner>();
        builder.Services.AddScoped<IPrivateFileStore, PrivateFileStore>();
        var deliveryMode = builder.Configuration["Delivery:Mode"] ?? "Manual";
        if (deliveryMode == "Simulation" && !builder.Environment.IsDevelopment() && !builder.Environment.IsEnvironment("Testing"))
            throw new InvalidOperationException("Delivery simulation must never run in Production.");
        var paymentMode = builder.Configuration["Payments:Mode"] ?? "Disabled";
        if (paymentMode == "VietQrSimulation")
        {
            var simulationAllowedInProduction = builder.Configuration.GetValue<bool>("Payments:AllowSimulationInProduction");
            if (!builder.Environment.IsDevelopment() && !builder.Environment.IsEnvironment("Testing")
                && !simulationAllowedInProduction)
            {
                throw new InvalidOperationException(
                    "VietQR simulation in Production is disabled by default. Set Payments:AllowSimulationInProduction=true only for a clearly labeled portfolio/demo deployment.");
            }

            builder.Services.AddSingleton<IExternalPayments, VietQrSimulation>();
        }
        else if (paymentMode == "VietQrManual")
        {
            builder.Services.Configure<VietQrManualOptions>(builder.Configuration.GetSection("VietQrManual"));
            builder.Services.AddSingleton<IExternalPayments, VietQrManualPayments>();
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
        builder.Services.AddScoped<SmtpMessageTransport>();
        builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection("Email"));
        builder.Services.Configure<ResendOptions>(builder.Configuration.GetSection("Resend"));
        builder.Services.AddHttpClient<ResendEmailClient>(client => client.Timeout = TimeSpan.FromSeconds(15))
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
        builder.Services.AddScoped<ResendMessageTransport>();
        builder.Services.AddScoped<EmailMessageTransport>();
        builder.Services.Configure<NotificationBridgeOptions>(builder.Configuration.GetSection("NotificationBridge"));
        builder.Services.AddHttpClient("notifications", client => client.Timeout = TimeSpan.FromSeconds(15))
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
        builder.Services.AddScoped<IMessageTransport, TransactionalMessageDispatcher>();
        AddHealthAssistant(builder);
        if (!builder.Environment.IsEnvironment("Testing"))
        {
            builder.Services.AddHostedService<MaintenanceWorker>();
        }
    }

    private static void AddHealthAssistant(WebApplicationBuilder builder)
    {
        var section = builder.Configuration.GetSection("HealthAssistant");
        builder.Services.Configure<HealthAssistantOptions>(section);
        var settings = section.Get<HealthAssistantOptions>() ?? new HealthAssistantOptions();
        builder.Services.AddSingleton(builder.Configuration.GetSection("HealthKnowledge").Get<HealthKnowledgeOptions>() ?? new HealthKnowledgeOptions());
        builder.Services.AddSingleton<HealthKnowledgeIndex>();
        builder.Services.AddScoped<HealthKnowledgeRetriever>();
        builder.Services.AddScoped<IHealthKnowledge>(sp => sp.GetRequiredService<HealthKnowledgeRetriever>());
        builder.Services.AddSingleton(sp => new HealthAssistantBudget(
            sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<HealthAssistantOptions>>().Value.DailyLimit, TimeProvider.System));
        if (settings.Provider == "Ollama")
        {
            if (!Uri.TryCreate(settings.BaseUrl, UriKind.Absolute, out var baseUrl) || baseUrl.Scheme is not ("http" or "https"))
                throw new InvalidOperationException("HealthAssistant:BaseUrl must be an absolute http(s) URL.");
            void Configure(HttpClient client)
            {
                client.BaseAddress = new Uri(baseUrl!.ToString().TrimEnd('/') + "/");
                client.Timeout = TimeSpan.FromSeconds(settings.TimeoutSeconds + 10);
            }
            builder.Services.AddSingleton<HealthAssistantGate>();
            builder.Services.AddHttpClient<IHealthAssistant, OllamaHealthAssistant>(Configure)
                .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
            builder.Services.AddHttpClient<ITextEmbedder, OllamaTextEmbedder>(Configure)
                .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
            if (!builder.Environment.IsEnvironment("Testing"))
                builder.Services.AddHostedService<HealthAssistantWarmup>();
        }
        else if (settings.Provider == "Cloudflare")
        {
            // Ollama model names are meaningless on Workers AI: fall back to models confirmed on the free plan.
            static void CloudflareDefaults(HealthAssistantOptions o)
            {
                if (string.IsNullOrWhiteSpace(o.Model) || !o.Model.StartsWith('@')) o.Model = "@cf/google/gemma-4-26b-a4b-it";
                if (string.IsNullOrWhiteSpace(o.EmbeddingModel) || !o.EmbeddingModel.StartsWith('@')) o.EmbeddingModel = "@cf/baai/bge-m3";
                // Non-reasoning multilingual model, used only if the main one fails or answers empty.
                if (string.IsNullOrWhiteSpace(o.FallbackModel)) o.FallbackModel = "@cf/meta/llama-4-scout-17b-16e-instruct";
                if (o.DailyLimit == 0) o.DailyLimit = 300;
            }
            CloudflareDefaults(settings);
            builder.Services.PostConfigure<HealthAssistantOptions>(CloudflareDefaults);
            if (string.IsNullOrWhiteSpace(settings.AccountId) || string.IsNullOrWhiteSpace(settings.ApiToken)
                || settings.ApiToken.Any(char.IsWhiteSpace) || string.IsNullOrWhiteSpace(settings.Model))
                throw new InvalidOperationException("HealthAssistant:Provider=Cloudflare requires HealthAssistant:AccountId, ApiToken and Model.");
            void Configure(HttpClient client)
            {
                client.BaseAddress = new Uri(CloudflareWorkersAi.Host);
                client.Timeout = TimeSpan.FromSeconds(settings.TimeoutSeconds + 10);
            }
            builder.Services.AddSingleton<HealthAssistantGate>();
            builder.Services.AddHttpClient<IHealthAssistant, CloudflareHealthAssistant>(Configure)
                .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
            builder.Services.AddHttpClient<ITextEmbedder, CloudflareTextEmbedder>(Configure)
                .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
            // No model to load, but building the vector index at startup still saves the first user a wait.
            if (!builder.Environment.IsEnvironment("Testing"))
                builder.Services.AddHostedService<HealthAssistantWarmup>();
        }
        else if (settings.Provider == "Disabled")
        {
            builder.Services.AddSingleton<IHealthAssistant, DisabledHealthAssistant>();
            builder.Services.AddSingleton<ITextEmbedder, DisabledTextEmbedder>();
        }
        else
        {
            throw new InvalidOperationException("Unsupported HealthAssistant:Provider.");
        }
    }
}





