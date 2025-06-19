using Hosting;
using Hosting.Common;
using SDK;

internal class Program
{
    private static void Main(string[] args)
    {
        CitadelWebApplicationBuilder.Create(args, new CitadelWebApplicationOptions()
        {
            Configure = Configure,
            WithServices = WithServices
        });

        // Adds services to the container.
        void WithServices(WebApplicationBuilder builder)
        {
            builder.Services
                .AddMemoryCache()
                .RegisterSdkModule()
                .AddHealthChecks();
        }

        // Configures the HTTP request pipeline.
        void Configure(WebApplication app)
        {
            if (app.Environment.IsDevelopment())
            {

            }

            app.UseSdkModule();
            app.MapHealthChecks("/health", HealthCheck.GetHealthCheckOptions());
        }
    }
}