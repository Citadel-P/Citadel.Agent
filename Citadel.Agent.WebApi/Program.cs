using Hosting;
using Hosting.OpenApi;
using Microsoft.AspNetCore.Http.Json;
using SDK;
using SDK.Serializer;
using WebApi.Helpers;
using WebApi.Routes;
using WebApi.Routes.Endpoints.STJContext;

CitadelWebApplicationBuilder.Create(args, new CitadelWebApplicationOptions()
{
    Configure = Configure,
    WithServices = WithServices,
    WithAdditionalJsonOptions = AdditionalJsonOptions
});

// Adds services to the container.
void WithServices(WebApplicationBuilder builder)
{
    builder.Services
        .AddOpenApi(cfg =>
        {
            cfg.AddSchemaTransformer<EnumSchemaFilter>();
            cfg.AddDocumentTransformer<ServerTransformer>();
            cfg.AddOperationTransformer<ProblemDetailDocumentFilter>();
        })
        .AddMemoryCache()
        .RegisterSdkModule(builder.Configuration)
        .AddHealthChecks();
}

// Configures the HTTP request pipeline.
void Configure(WebApplication app)
{
    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();
        app.UseSwaggerUI(options => {
            options.AddCustomSwaggerUIOptions(app.Environment.IsDevelopment());
            options.SwaggerEndpoint("/openapi/v1.json", "v1");
        });
    }

    app.MapPublicEndpoints();
    app.UseSdkModule();
    app.MapHealthChecks("/health", HealthCheckOptionsHelper.GetHealthCheckOptions());
}

void AdditionalJsonOptions(JsonOptions options)
{
    options.SerializerOptions.TypeInfoResolverChain.Add(WebApiJsonContext.Default);
    SDKContext.RegisterContexts(options.SerializerOptions.TypeInfoResolverChain);
}