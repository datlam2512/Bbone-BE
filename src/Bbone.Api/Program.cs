using Bbone.Api.Hosting;

var builder = WebApplication.CreateBuilder(args);
if (builder.Environment.IsDevelopment())
{
    // Local credentials stay outside source control; environment variables retain priority.
    builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: false)
        .AddEnvironmentVariables().AddCommandLine(args);
}
builder.AddBboneServices();
var app = builder.Build();
// Migration jobs update the schema and exit without starting the HTTP server.
if (await app.ApplyRequestedMigrationsAsync())
{
    return;
}
// A separate, explicitly enabled one-shot job can create the first Production admin.
if (await app.CreateProductionAdminIfRequestedAsync())
{
    return;
}

app.UseBbonePipeline();
app.MapBboneRoutes();
await app.InitializeDevelopmentDataAsync();
await app.RunAsync();
// WebApplicationFactory uses this entry point in integration tests.
public partial class Program;

