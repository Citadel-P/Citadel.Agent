using Quartz;
using Microsoft.Extensions.Logging;
using SDK.Services;

namespace SDK.JobTasks;

/// <summary>
/// A background job that start monitoring the Daemon events - tigers only at application startup
/// </summary>
internal sealed class MonitorEventsJob(IDockerClient dockerClient, ISchedulerFactory schedulerFactory, IStreamUtilService streamUtilService, ILogger<MonitorEventsJob> logger) : IJob
{
    private IScheduler _scheduler;

    public static readonly JobKey JobKey = new(nameof(MonitorEventsJob), "DockerEvents");

    /// <inheritdoc />
    public async ValueTask Execute(IJobExecutionContext context)
    {
        try
        {
            _scheduler = await schedulerFactory.GetScheduler();
            Task<Stream> tsc = dockerClient.SystemEvents(null, null, null, context.CancellationToken);
            var events = streamUtilService.MonitorStreamForMessagesAsync<EventMessage>(tsc, context.CancellationToken);
            await foreach (var ev in events)
            {
                HandleEvent(ev);
            }
        }
        catch (OperationCanceledException ex)
        {
            logger.LogInformation(ex, "Operation was canceled");
        }
        catch (Exception ex) 
        {
            logger.LogError(ex, "{Message}", ex.Message);
            throw;
        }
    }

    private void HandleEvent(EventMessage message)
    {
        if (message == null) return;

        switch (message.Type)
        {
            case EventMessageType.Container: HandleContainerEvent(message); break;
            case EventMessageType.Network: HandleNetworkEvent(message); break;
            case EventMessageType.Volume: HandleVolumeEvent(message); break;
            case EventMessageType.Image: HandleImageEvent(message); break;
            case EventMessageType.Service: HandleServiceEvent(message); break;
            case EventMessageType.Node: HandleNodeEvent(message); break;
            case EventMessageType.Secret: HandleSecretEvent(message); break;
            case EventMessageType.Config: HandleConfigEvent(message); break;
        }
    }

    private async void HandleContainerEvent(EventMessage message)
    {
        switch (message.Action)
        {
            case "start":
            case "restart":
            case "pause":
            case "unpause":
            //case "create": daemon will follow with start action
            case "destroy":
            case "stop":
                await Task.Delay(500);
                await _scheduler.TriggerJob(ContainersInfoJob.JobKey);
                break;
        }
    }

    private void HandleImageEvent(EventMessage message)
    {
        // todo
    }

    private void HandleVolumeEvent(EventMessage message)
    {
        // todo
    }

    private void HandleNetworkEvent(EventMessage message)
    {
        // todo
    }

    private void HandleSecretEvent(EventMessage message)
    {
        // todo
    }

    private void HandleNodeEvent(EventMessage message)
    {
        // todo
    }

    private void HandleServiceEvent(EventMessage message)
    {
        // todo
    }

    private void HandleConfigEvent(EventMessage message)
    {
        // todo
    }

}