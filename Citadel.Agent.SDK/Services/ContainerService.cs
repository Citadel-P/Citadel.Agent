using System.Text.Json;
using Contracts.Broker.EventMessaging.Publisher;
using Contracts.Broker.Models;
using SDK.Mappers;

namespace SDK.Services;

public interface IContainerService
{
    Task<ContainerStat> GetStats(string containerId, CancellationToken cancellationToken);
    Task HandleEvent(EventMessage @event, CancellationToken cancellationToken);
}

internal class ContainerService(IDockerClient dockerClient, IPublisher publisher, ICacheService cacheService) : IContainerService
{
    public async Task<ContainerStat> GetStats(string containerId, CancellationToken cancellationToken)
    {
        ContainerStatsResponse response = await dockerClient.ContainerStats(containerId, false, false, cancellationToken);

        // Calculate the memory usage of the container
        var memoryUsage = response.MemoryStats.Usage - (response.MemoryStats.Stats != null ?  response.MemoryStats.Stats["cache"] : 0);
        var memoryLimit = response.MemoryStats.Limit;

        // Calculate the Cpu usage of the container
        double cpuDelta = response.CPUStats.CPUUsage.TotalUsage - response.PreCPUStats.CPUUsage.TotalUsage;
        double systemCpuDelta = response.CPUStats.SystemUsage - response.PreCPUStats.SystemUsage;
        double numberCpus = response.CPUStats.OnlineCPUs;
        double cpuUsage = double.Round((cpuDelta / systemCpuDelta) * numberCpus * 100.0, 2);

        ulong rxBytes = 0, txBytes = 0;
        // Calculate the network usage
        if (response.Networks != null)
        {
            foreach (var network in response.Networks)
            {
                rxBytes += network.Value.RxBytes;
                txBytes += network.Value.TxBytes;
            }
        }
        
        return new (MemoryUsage: memoryUsage, MemoryLimit: memoryLimit, CpuUsage: cpuUsage, RxBytes: rxBytes, TxBytes: txBytes);
    }
    private static bool IsContainerOffline(string action) => action == "stop" || action == "pause" || action == "destroy" || action == "create";

    public async Task HandleEvent(EventMessage @event, CancellationToken cancellationToken)
    {
        if (@event.Action == "kill" || @event.Action == "die" || @event.Action.StartsWith("exec_") )
        {
            return;
        }

        ContainerInfoMessage container = new() { Id = @event.Actor.ID };
        ContainerStat containerStat = IsContainerOffline(@event.Action) ? new ContainerStat(0, 0, 0, 0, 0) : await GetStats(@event.Actor.ID, cancellationToken);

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

        container.ContainerStat = new ContainerStatMessage()
        {
            MemoryLimit = containerStat.MemoryLimit,
            MemoryUsage = containerStat.MemoryUsage,
            CpuUsage = containerStat.CpuUsage,
            RxBytes = containerStat.RxBytes,
            TxBytes = containerStat.TxBytes
        };

        var message = new ContainerEventMessage() 
        {
            ID = await cacheService.GetDaemonId(cancellationToken),
            Action = @event.Action,
            ContainerId = @event.Actor.ID,
            ContainerInfo = container
        };

        await publisher.PublishAsync(message, cancellationToken);
    }
}

public record ContainerStat(double MemoryUsage, double MemoryLimit, double CpuUsage, ulong RxBytes, ulong TxBytes);
