using Application.EdgeAgents;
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
        services.RegisterDockerClient();

        if (EdgeAgentOptions.IsEdgeMode())
        {
            services
                .AddSingleton(EdgeAgentOptions.FromEnvironment())
                .AddSingleton<EdgeAgentKeyStore>()
                .AddSingleton<EdgeAgentIdentityStore>()
                .AddSingleton<EdgeAgentEnrollmentState>()
                .AddSingleton<EdgeCommandDispatcher>()
                .AddHostedService<EdgeAgentHostedService>();

            return services;
        }

        services
            .AddSingleton<INonceReplayProtection, NonceReplayProtection>()
            .AddSingleton<AgentVerificationInterceptor>()
            .AddGrpc(options =>
            {
                options.Interceptors.Add<AgentVerificationInterceptor>();
                options.MaxReceiveMessageSize = EdgeAgentDefaults.MaxEnvelopePayloadBytes;
                options.MaxSendMessageSize = EdgeAgentDefaults.MaxEnvelopePayloadBytes;
            });

        return services;
    }

    public static void UseSdkModule(this WebApplication app)
    {
        if (EdgeAgentOptions.IsEdgeMode())
        {
            return;
        }

        app.MapGrpcService<DeploymentGrpcService>();
        app.MapGrpcService<ContainerGrpcService>();
        app.MapGrpcService<PlatformGrpcService>();
        app.MapGrpcService<NetworkGrpcService>();
        app.MapGrpcService<ImageGrpcService>();
        app.MapGrpcService<VolumeGrpcService>();
        app.MapGrpcService<StackGrpcService>();
    }
}
