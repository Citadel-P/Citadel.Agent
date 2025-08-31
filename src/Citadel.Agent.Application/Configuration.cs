using Application.Security;
using Application.Services;
using Citadel.Agent.Common.V1;
using Hosting.Common.ObjectPoolManager.Policies;
using Hosting.DockerClient;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.ObjectPool;

namespace Application;

public static class Configuration
{
    public static IServiceCollection RegisterSdkModule(this IServiceCollection services)
    {
        services
            .AddSingleton<AgentVerificationInterceptor>()
            .AddGrpc(options =>
            {
                options.Interceptors.Add<AgentVerificationInterceptor>();
            });

        services
            .AddPooledInstances()
            .RegisterDockerClient();

        return services;
    }

    private static IServiceCollection AddPooledInstances(this IServiceCollection services)
    {
        return services
            .AddSingleton<IPooledObjectPolicy<ContainerMessage>, ObjectPoolPolicy<ContainerMessage>>()
            .AddSingleton<IPooledObjectPolicy<ContainerStatMessage>, ObjectPoolPolicy<ContainerStatMessage>>()
            .AddSingleton<IPooledObjectPolicy<Dictionary<string, ContainerStatMessage>>, DictionaryPooledPolicy<string, ContainerStatMessage>>();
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