using Hosting.Common.Pipelines;
using Hosting.Common.Pipelines.Interfaces;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Application.Services;
using Citadel.SourceGen;
using Hosting.DockerClient;

namespace Application;

public static class Configuration
{
    /// <summary>
    /// Add SDK dependencies to DI container.
    /// </summary>
    public static IServiceCollection RegisterSdkModule(this IServiceCollection services)
    {
        services.AddGrpc();
        services.RegisterDockerClient();

        services
             .AddMediator(options =>
             {
                 options.ServiceLifetime = ServiceLifetime.Scoped;
             })
             .AddSingleton<IErrorFactoryProvider, ErrorFactoryProvider>()
             .AddSingleton<IValidatorMetadataProvider, ValidatorMetadataProvider>()
             .AddSingleton(typeof(IPipelineBehavior<,>), typeof(ValidatorBehavior<,>));

        return services;
    }

    public static void UseSdkModule(this WebApplication app)
    {
        app.MapGrpcService<ContainerGrpcService>();
        app.MapGrpcService<PlatformGrpcService>();
        app.MapGrpcService<NetworkGrpcService>();
        app.MapGrpcService<ImageGrpcService>();
        app.MapGrpcService<VolumeGrpcService>();
    }
}