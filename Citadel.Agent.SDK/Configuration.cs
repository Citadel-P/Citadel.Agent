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

namespace SDK;

public static class Configuration
{
    /// <summary>
    /// Add SDK dependencies to DI container.
    /// </summary>
    public static IServiceCollection RegisterSdkModule(this IServiceCollection services, IConfiguration configuration)
    {
        var citadelUrl = configuration.GetRequiredSection("CitadelUrl").Value;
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

        services
           .AddRefitClient<ICitadelClient>(new RefitSettings()
           {
               ContentSerializer = new STJSourceGeneratorSerializer()
           })
           .ConfigureHttpClient(c =>
           {
               c.BaseAddress = new Uri(citadelUrl);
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
}