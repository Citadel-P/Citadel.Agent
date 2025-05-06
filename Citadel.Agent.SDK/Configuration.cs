using System.Reflection;
using SDK.Factories;
using FluentValidation;
using Mediator;
using Microsoft.Extensions.DependencyInjection;
using Refit;
using SDK.Serializer;
using Hosting.Common.Pipelines;
using Microsoft.Extensions.Configuration;
using SDK.Services;
using Microsoft.AspNetCore.Builder;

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
            .AddValidatorsFromAssembly(Assembly.GetExecutingAssembly(), includeInternalTypes: true, lifetime: ServiceLifetime.Singleton)
            .AddMediator(options =>
            {
                options.ServiceLifetime = ServiceLifetime.Scoped;
            })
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