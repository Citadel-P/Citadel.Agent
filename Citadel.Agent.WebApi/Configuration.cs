using Contracts.Broker.EventMessaging.Options;
using Contracts.Broker.EventMessaging.Publisher;

namespace WebApi;

internal static partial class Configuration
{
    public static IServiceCollection RegisterWebApiModule(this IServiceCollection services, IConfiguration configuration)
    {
        var busConfig = configuration.GetSection("BusConfiguration").Get<BusConfigurationOptions>() ??
                          throw new ArgumentNullException("Broker configuration is missing.");

        // If the RabbitMQ url is not provided then we assume that it is hosted on the same machine as the Manager server
        
        services
            .AddMemoryCache()
            .RegisterPublisher(busConfig);

        return services;
    }
}