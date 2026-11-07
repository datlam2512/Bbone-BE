using Bbone.Api.Hosting;

var builder = WebApplication.CreateBuilder(args);
builder.AddBboneServices();
var app = builder.Build();
// Migration jobs update the schema and exit without starting the HTTP server.
if (await app.ApplyRequestedMigrationsAsync())
{
    return;
}

app.UseBbonePipeline();
app.MapBboneRoutes();
await app.InitializeDevelopmentDataAsync();
await app.RunAsync();
// WebApplicationFactory uses this entry point in integration tests.
public partial class Program;
