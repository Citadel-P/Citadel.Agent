using Application.Security;
using Application.Services;
using Hosting.DockerClient;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace Application;

public static class Configuration
{
    public static IServiceCollection RegisterSdkModule(this IServiceCollection services)
    {
        services
            .AddSingleton<INonceReplayProtection, NonceReplayProtection>()
            .AddSingleton<AgentVerificationInterceptor>()
            .AddGrpc(options =>
            {
                options.Interceptors.Add<AgentVerificationInterceptor>();
            });

        services
            .RegisterDockerClient();

        return services;
    }

    public static void UseSdkModule(this WebApplication app)
    {
        app.MapGrpcService<DeploymentGrpcService>();
        app.MapGrpcService<ContainerGrpcService>();
        app.MapGrpcService<PlatformGrpcService>();
        app.MapGrpcService<NetworkGrpcService>();
        app.MapGrpcService<ImageGrpcService>();
        app.MapGrpcService<VolumeGrpcService>();
        app.MapGrpcService<StackGrpcService>();
    }
}
