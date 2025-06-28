using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Application.Services;
using Hosting.DockerClient;

namespace Application;

public static class Configuration
{
    public static IServiceCollection RegisterSdkModule(this IServiceCollection services)
    {
        services.AddGrpc();
        services.RegisterDockerClient();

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