using System.Reflection;
using SDK.Factories;
using FluentValidation;
using Mediator;
using Microsoft.Extensions.DependencyInjection;
using Refit;
using SDK.Serializer;
using Hosting.Common.Pipelines;
using SDK.JobTasks;
using Microsoft.Extensions.Configuration;
using SDK.Services;
using Citadel.Server.Gcontainers;
using Citadel.Server.GPlatform;
using Microsoft.AspNetCore.Builder;

namespace SDK;

public static class Configuration
{
    /// <summary>
    /// Add SDK dependencies to DI container.
    /// </summary>
    public static IServiceCollection RegisterSdkModule(this IServiceCollection services, IConfiguration configuration)
    {
        var citadelUrl = Environment.GetEnvironmentVariable("CitadelUrl");
        services
            .AddRefitClient<IDockerClient>(new RefitSettings()
            {
                ContentSerializer = new STJSourceGeneratorSerializer()
            })
            .ConfigureHttpClient(c =>
            {
                c.BaseAddress = new Uri("http://localhost/");
            })
            .ConfigurePrimaryHttpMessageHandler(SocketFactory.CreateMessageHandler);

        services.AddGrpc();
        services
            .AddGrpcClient<gContainers.gContainersClient>(c =>
            {
                c.Address = new Uri(citadelUrl);
            });
        services
            .AddGrpcClient<gPlatform.gPlatformClient>(c =>
            {
                c.Address = new Uri(citadelUrl);
            });

       services
            .AddTaskJobs(configuration)
            .AddValidatorsFromAssembly(Assembly.GetExecutingAssembly(), includeInternalTypes: true, lifetime: ServiceLifetime.Singleton)
            .AddMediator(options =>
            {
                options.ServiceLifetime = ServiceLifetime.Scoped;
            })
            .AddSingleton(typeof(IPipelineBehavior<,>), typeof(ValidatorBehaviour<,>))
            .AddSingleton<ICacheService, CacheService>()
            .AddSingleton<IStreamUtilService, StreamUtilService>()
            .AddSingleton<IContainerService, ContainerService>()
            .AddSingleton<ISystemInfoService, SystemInfoService>();

        return services;
    }

    public static void UseSdkModule(this WebApplication app)
    {
        app.MapGrpcService<ContainersGrpcService>();
        app.MapGrpcService<PlatformGrpcService>();
    }
}