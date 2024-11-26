using Quartz;
using Microsoft.Extensions.Logging;
using SDK.Services;

namespace SDK.JobTasks;

/// <summary>
/// A background job that start monitoring the Daemon events - tigers only at application startup
/// </summary>
internal sealed class MonitorEventsJob(
    IDockerClient dockerClient, 
    IContainerService containerService,
    IStreamUtilService streamUtilService, 
    ILogger<MonitorEventsJob> logger) : IJob
{

    public static readonly JobKey JobKey = new(nameof(MonitorEventsJob), "DockerEvents");

    /// <inheritdoc />
    public async ValueTask Execute(IJobExecutionContext context)
    {
        try
        {
            Task<Stream> tsc = dockerClient.SystemEvents(null, null, null, context.CancellationToken);
            var events = streamUtilService.MonitorStreamForMessagesAsync<EventMessage>(tsc, context.CancellationToken);
            await foreach (var ev in events)
            {
                HandleEvent(ev, context.CancellationToken);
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

    private void HandleEvent(EventMessage message, CancellationToken cancellationToken)
    {
        if (message == null) return;

        switch (message.Type)
        {
            case EventMessageType.Container: containerService.HandleEvent(message, cancellationToken); break;
            case EventMessageType.Network: HandleNetworkEvent(message); break;
            case EventMessageType.Volume: HandleVolumeEvent(message); break;
            case EventMessageType.Image: HandleImageEvent(message); break;
            case EventMessageType.Service: HandleServiceEvent(message); break;
            case EventMessageType.Node: HandleNodeEvent(message); break;
            case EventMessageType.Secret: HandleSecretEvent(message); break;
            case EventMessageType.Config: HandleConfigEvent(message); break;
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