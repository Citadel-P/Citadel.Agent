using Hosting.Common.Pipelines;
using Hosting.Common.Pipelines.Interfaces;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Refit;
using SDK.Factories;
using SDK.Serializer;
using SDK.Services;
using Citadel.SourceGen;

namespace SDK;

public static class Configuration
{
    /// <summary>
    /// Add SDK dependencies to DI container.
    /// </summary>
    public static IServiceCollection RegisterSdkModule(this IServiceCollection services)
    {
        services
            .AddRefitClient<IDockerClient>(new RefitSettings()
            {
                ContentSerializer = new STJSourceGeneratorSerializer()
            })
            .ConfigureHttpClient(c =>
            {
                c.BaseAddress = new Uri("http://localhost");
            })
            .ConfigurePrimaryHttpMessageHandler(SocketFactory.CreateMessageHandler);

        services.AddGrpc();
       
       services
            .AddMediator(options =>
            {
                options.ServiceLifetime = ServiceLifetime.Scoped;
            })
            .AddSingleton<IErrorFactoryProvider, ErrorFactoryProvider>()
            .AddSingleton<IValidatorMetadataProvider, ValidatorMetadataProvider>()
            .AddSingleton(typeof(IPipelineBehavior<,>), typeof(ValidatorBehavior<,>))
            .AddSingleton<ICacheService, CacheService>()
            .AddSingleton<IStreamUtilService, StreamUtilService>()
            .AddSingleton<IContainerService, ContainerService>()
            .AddSingleton<IPlatformService, PlatformService>()
            .AddSingleton<IMonitorEventsService, MonitorEventsService>();

        return services;
    }

    public static void UseSdkModule(this WebApplication app)
    {
        app.MapGrpcService<ContainersGrpcService>();
        app.MapGrpcService<PlatformGrpcService>();
        app.MapGrpcService<NetworksGrpcService>();
        app.MapGrpcService<ImagesGrpcService>();
        app.MapGrpcService<VolumesGrpcService>();
    }
}