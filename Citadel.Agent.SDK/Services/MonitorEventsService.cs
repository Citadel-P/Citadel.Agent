using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using Agent.Server.Containers;
using Citadel.Common;
using Hosting.Common.Converters;
using Microsoft.Extensions.Options;
using SDK.Mappers;
using SDK.Serializer;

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
        var tsc = dockerClient.SystemEvents(null, null, null, cancellationToken);
        var events = streamUtilService.MonitorStreamForMessagesAsync<EventMessage>(tsc, MonitorEventsJsonContext.Default.EventMessage, cancellationToken);
        await foreach (var ev in events)
        {
            var result = await GetEvent(ev, cancellationToken);
            if (result != null)
            {
                yield return result;
            }
        }
    }

    private async Task<DaemonEventReply> GetEvent(EventMessage message, CancellationToken cancellationToken)
    {
        if (message == null)
            return null;

        return message.Type switch
        {
            EventMessageType.Container => await GetContainerEvent(message, cancellationToken),
            _ => null,
        };
    }

    private static bool IsContainerOffline(string action)
        => action == "stop" || action == "pause" || action == "destroy" || action == "create";

    private async Task<DaemonEventReply> GetContainerEvent(EventMessage @event, CancellationToken cancellationToken)
    {
        if (@event.Action == "kill" || @event.Action == "die" || @event.Action.StartsWith("exec_"))
            return null;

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

            await Task.Delay(500, cancellationToken);
            var containerList = await dockerClient.ContainerList(true, null, null, JsonSerializer.Serialize(filters, FilterJsonContext.Default.DictionaryStringListString), cancellationToken);
            container = ContainerMapper.Map(containerList.First());
        }

        // Update container stats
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

    private async Task<ContainerStatMessage> GetContainerStats(string containerId, CancellationToken cancellationToken)
    {
        var result = await containerService.GetStats(containerId, cancellationToken);
        return result.IsSuccess(out var stats)
            ? stats
            : new ContainerStatMessage() { CpuUsage = 0, MemoryLimit = 0, MemoryUsage = 0, RxBytes = 0, TxBytes = 0 };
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


[JsonSourceGenerationOptions(
    GenerationMode = JsonSourceGenerationMode.Default,
    Converters = [ typeof(NullableEnumConverter<EventMessageType>), typeof(NullableEnumConverter<EventMessageScope>)]
)]
[JsonSerializable(typeof(EventMessage))]
[JsonSerializable(typeof(EventActor))]
[JsonSerializable(typeof(IDictionary<string, string>))]

public partial class MonitorEventsJsonContext : JsonSerializerContext
{
}