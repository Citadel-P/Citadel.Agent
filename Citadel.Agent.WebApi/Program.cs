using Contracts.Broker.EventMessaging;
using Hosting;
using SDK;
using WebApi;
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
        .RegisterWebApiModule(builder.Configuration)
        .RegisterSdkModule(builder.Configuration)
        .AddHealthChecks().AddCheck<BrockerHealthCheck>("Event Bus");
}

// Configures the HTTP request pipeline.
void Configure(WebApplication app)
{
    app.MapControllers();
    app.MapHealthChecks("/health", HealthCheckOptionsHelper.GetHealthCheckOptions());
}

void AdditionalJsonOptions(JsonOptions options)
    => options.JsonSerializerOptions.TypeInfoResolver = WebApiJsonContext.Default;