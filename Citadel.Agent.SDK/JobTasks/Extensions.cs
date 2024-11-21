using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Quartz;
using SDK.Configurations;

namespace SDK.JobTasks;

internal static class Extensions
{
    public static IServiceCollection AddTaskJobs(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddQuartz(q =>
        {
            var jobConfig = configuration.GetSection(nameof(JobConfiguration)).Get<JobConfiguration>();

            // Add SystemInfo job
            q.AddJob<SystemInfoJob>(opts => opts.WithIdentity(SystemInfoJob.JobKey));
            q.AddTrigger(opts => opts
                .ForJob(SystemInfoJob.JobKey)
                .StartNow()
                .WithSimpleSchedule(x => x
                    .WithInterval(TimeSpan.FromSeconds(jobConfig.SystemInfoInterval))
                    .RepeatForever())
            );

            // Add ContainersInfo job
            q.AddJob<ContainersInfoJob>(opts => opts.WithIdentity(ContainersInfoJob.JobKey));
            q.AddTrigger(opts => opts
                .ForJob(ContainersInfoJob.JobKey)
                .StartNow()
                .WithSimpleSchedule(x => x
                    .WithInterval(TimeSpan.FromSeconds(jobConfig.ContainersInfoInterval))
                    .RepeatForever())
            );

            // Add MonitorEvents job
            q.AddJob<MonitorEventsJob>(opts => opts.WithIdentity(MonitorEventsJob.JobKey));
            q.AddTrigger(opts => opts
                .ForJob(MonitorEventsJob.JobKey)
                .StartNow()
            );

        });

        services.AddQuartzHostedService(options =>
        {
            // When shutting down we want jobs to complete gracefully
            options.WaitForJobsToComplete = true;
        });

        return services;
    }
}