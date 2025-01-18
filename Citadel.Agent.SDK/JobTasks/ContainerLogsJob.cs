using Citadel.Server.Gcontainers;
using Microsoft.Extensions.Logging;
using Quartz;
using SDK.Helpers;
using SDK.Services;

namespace SDK.JobTasks;

internal sealed class ContainerLogsJob(
    IDockerClient dockerClient, 
    ICacheService cacheService,
    gContainers.gContainersClient client, 
    IStreamUtilService streamUtilService,
    ILogger<ContainerLogsJob> logger) : IJob
{
    const int Job_Cancels_After = 60 * 60; // seconds
    const int Send_Logs_After = 5 * 1000; // ms
    const int Max_Queue_Size = 20;
    public async ValueTask Execute(IJobExecutionContext context)
    {
        try
        {
            var daemonId = await cacheService.GetDaemonId(context.CancellationToken);
            using var cst = context.CancellationToken.WithTimeout(Job_Cancels_After);
            var containerId = context.MergedJobDataMap.GetString("ContainerId");
            var requestId = context.MergedJobDataMap.GetString("RequestId");
            var stream = dockerClient.ContainerLogs(id: containerId, follow: true, stdout: true, stderr: true, since: 0, until: 0, timestamps: true, tail: "50", cst.Token);
            var enumerator = streamUtilService.MonitorStreamForMessagesAsync(stream, cst.Token).GetAsyncEnumerator();

            bool hasNext = false;
            var messages = new List<string>();
            // Bulk instead of sending one message at a time
            do
            {
                var moveNext = Task.Run(async () => await enumerator.MoveNextAsync());
                var timeoutTask = Task.Delay(Send_Logs_After, cst.Token);
                await Task.WhenAny(timeoutTask, moveNext);

                if (messages.Count >= Max_Queue_Size || timeoutTask.IsCompleted)
                {
                    var containerLogsMessage = new ContainerLogMessage()
                    {
                        Id = daemonId,
                        Messages = { messages },
                        RequestId = requestId,
                        ContainerId = containerId
                    };

                    await client.ContainerLogsAsync(containerLogsMessage, cancellationToken: cst.Token);

                    // Reset
                    messages.Clear();
                }

                hasNext = await moveNext;
                if (hasNext)
                {
                    messages.Add(enumerator.Current);
                }

            } while (hasNext);
        }
        catch (OperationCanceledException ex) 
        {
            logger.LogInformation(ex, "Operation was canceled");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Message}", ex.Message);
        }
    }
}

internal static class ContainerLogsJobExtension
{
    public static JobKey GetJobKey(Guid requestId) => new(requestId.ToString(), "ContainerLog");

    public static async Task EnqueueContainerLogsJob(this IScheduler scheduler, string containerId, Guid requestId, ILogger logger, CancellationToken cancellationToken)
    {
        var jobKey = GetJobKey(requestId);
        try
        {
            if (!await scheduler.CheckExists(jobKey, cancellationToken))
            {
                var job = JobBuilder.Create<ContainerLogsJob>()
                                            .WithIdentity(jobKey)
                                            .UsingJobData("ContainerId", containerId)
                                            .UsingJobData("RequestId", requestId.ToString())
                                            .Build();

                var trigger = TriggerBuilder.Create()
                                .ForJob(job)
                                .WithSimpleSchedule()
                                .StartNow()
                                .Build();

                await scheduler.ScheduleJob(job, trigger, cancellationToken);
                logger.LogInformation("Job {JobKey} has been scheduled", jobKey);

            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Message}", ex.Message);
        }
    }

    public static async Task AbortContainerLogsJob(this IScheduler scheduler, Guid requestId, ILogger logger, CancellationToken cancellationToken)
    {
        var jobKey = GetJobKey(requestId);
        if (await scheduler.CheckExists(jobKey, cancellationToken))
        {
            await scheduler.Interrupt(GetJobKey(requestId), cancellationToken);
            logger.LogInformation("Job {JobKey} has been aborted", jobKey);
        }
    }
}
