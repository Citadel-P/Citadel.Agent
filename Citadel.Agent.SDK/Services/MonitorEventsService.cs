using System.Runtime.CompilerServices;
using System.Text.Json;
using Agent.Server.Containers;
using Citadel.Common;
using SDK.Mappers;

namespace SDK.Services;

public interface IMonitorEventsService
{
    IAsyncEnumerable<DaemonEventReply> StreamEvents(CancellationToken cancellationToken);
}

internal class MonitorEventsService(
    IDockerClient dockerClient,
    IContainerService containerService,
    IStreamUtilService streamUtilService,
    ICacheService cacheService) : IMonitorEventsService
{
    public async IAsyncEnumerable<DaemonEventReply> StreamEvents([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        Task<Stream> tsc = dockerClient.SystemEvents(null, null, null, cancellationToken);
        var events = streamUtilService.MonitorStreamForMessagesAsync<EventMessage>(tsc, cancellationToken);
        await foreach (var ev in events)
        {
            yield return await GetEvent(ev, cancellationToken);
        } 
    }

    private async Task<DaemonEventReply> GetEvent(EventMessage message, CancellationToken cancellationToken)
    {
        if (message == null) return null;

        return message.Type switch
        {
            EventMessageType.Container => await GetContainerEvent(message, cancellationToken),
            _ => null,
        };
    }

    private static bool IsContainerOffline(string action) => action == "stop" || action == "pause" || action == "destroy" || action == "create";

    private async Task<DaemonEventReply> GetContainerEvent(EventMessage @event, CancellationToken cancellationToken)
    {
        if (@event.Action == "kill" || @event.Action == "die" || @event.Action.StartsWith("exec_"))
        {
            return null;
        }

        ContainerMessage container = new() { Id = @event.Actor.ID };
        ContainerStatMessage containerStat = IsContainerOffline(@event.Action)
            ? new ContainerStatMessage() { CpuUsage = 0, MemoryLimit = 0, MemoryUsage = 0, RxBytes = 0, TxBytes = 0 }
            : await GetContainerStats(@event.Actor.ID, cancellationToken);

        if (@event.Action != "destroy")
        {
            var filters = new Dictionary<string, List<string>>
            {
                ["id"] = [@event.Actor.ID]
            };
            container = await await Task
                .Delay(500, cancellationToken)
                .ContinueWith(async _ => ContainerMapper.Map(await dockerClient.ContainerList(true, null, null, JsonSerializer.Serialize(filters), cancellationToken)).Single());
        }

        container.ContainerStatMessage = new ContainerStatMessage()
        {
            MemoryLimit = containerStat.MemoryLimit,
            MemoryUsage = containerStat.MemoryUsage,
            CpuUsage = containerStat.CpuUsage,
            RxBytes = containerStat.RxBytes,
            TxBytes = containerStat.TxBytes
        };

        return new DaemonEventReply()
        {
            Id = await cacheService.GetDaemonId(cancellationToken),
            Action = @event.Action,
            ContainerId = @event.Actor.ID,
            EventMessageType = Agent.Server.Containers.EventMessageType.Container,
            Container = container
        };
    }

    private async Task <ContainerStatMessage> GetContainerStats(string containerId, CancellationToken cancellationToken)
    {
        var result = await containerService.GetStats(containerId, cancellationToken);
        return result.IsSuccess(out var stats) ? stats : new ContainerStatMessage()
        {
            MemoryLimit = 0,
            MemoryUsage = 0,
            CpuUsage = 0,
            RxBytes = 0,
            TxBytes = 0
        };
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
