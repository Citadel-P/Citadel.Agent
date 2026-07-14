using Hosting;
using Hosting.Common;
using Application;

await CitadelWebApplicationBuilder.Create(args, new CitadelWebApplicationOptions()
{
    Configure = Configure,
    WithServices = WithServices
});

void WithServices(WebApplicationBuilder builder)
{
    builder.Services
        .AddMemoryCache()
        .AddRateLimiter()
        .RegisterSdkModule()
        .AddHealthChecks();
}

void Configure(WebApplication app)
{
    app.UseSdkModule();
    app.MapHealthChecks("/health", HealthCheck.GetHealthCheckOptions());
}
