using Hosting;
using SDK;
using WebApi.Controllers.V1.STJContext;
using WebApi.Helpers;
using Microsoft.AspNetCore.Mvc;

DTWebApplicationBuilder.Create(args, new DTWebApplicationOptions()
{
    Configure = Configure,
    WithServices = WithServices,
    WithAdditionalJsonOptions = AdditionalJsonOptions
});

// Adds services to the container.
void WithServices(WebApplicationBuilder builder)
{
    builder.Services
        .AddMemoryCache()
        .RegisterSdkModule(builder.Configuration)
        .AddHealthChecks();
}

// Configures the HTTP request pipeline.
void Configure(WebApplication app)
{
    app.MapControllers();
    app.MapHealthChecks("/health", HealthCheckOptionsHelper.GetHealthCheckOptions());
}

void AdditionalJsonOptions(JsonOptions options)
    => options.JsonSerializerOptions.TypeInfoResolver = WebApiJsonContext.Default;