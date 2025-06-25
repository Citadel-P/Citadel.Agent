using Hosting;
using Hosting.Common;
using Application;

internal class Program
{
    private static void Main(string[] args)
    {
        CitadelWebApplicationBuilder.Create(args, new CitadelWebApplicationOptions()
        {
            Configure = Configure,
            WithServices = WithServices
        });

        void WithServices(WebApplicationBuilder builder)
        {
            builder.Services
                .AddMemoryCache()
                .RegisterSdkModule()
                .AddHealthChecks();
        }

        void Configure(WebApplication app)
        {
            app.UseSdkModule();
            app.MapHealthChecks("/health", HealthCheck.GetHealthCheckOptions());
        }
    }
}