using Hosting;
using Hosting.Common;
using Application;
using Agent.WebApi.Transport;

await CitadelWebApplicationBuilder.Create(args, new CitadelWebApplicationOptions()
{
    Configure = Configure,
    WithServices = WithServices
});

void WithServices(WebApplicationBuilder builder)
{
    var transportSettings = AgentTransportSettings.Load();
    builder.ConfigureTransport(transportSettings);

    builder.Services
        .AddMemoryCache()
        .AddRateLimiter()
        .RegisterSdkModule()
        .AddHealthChecks();
}

void Configure(WebApplication app)
{
    app.LogTransport(
        app.Services.GetRequiredService<AgentTransportSettings>());
    app.UseSdkModule();
    app.MapHealthChecks("/health", HealthCheck.GetHealthCheckOptions());
}
