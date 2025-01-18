using System.Text.Json;
using Citadel.Server.Gcontainers;
using SDK.Mappers;

namespace SDK.Services;

public interface IContainerService
{
    Task<ContainerStatMessage> GetStats(string containerId, CancellationToken cancellationToken);
    Task HandleEvent(EventMessage @event, CancellationToken cancellationToken);
}

internal class ContainerService(IDockerClient dockerClient, gContainers.gContainersClient client, ICacheService cacheService) : IContainerService
{
    public async Task<ContainerStatMessage> GetStats(string containerId, CancellationToken cancellationToken)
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

        long rxBytes = 0, txBytes = 0;
        // Calculate the network usage
        if (response.Networks != null)
        {
            foreach (var network in response.Networks)
            {
                rxBytes += (long)network.Value.RxBytes;
                txBytes += (long)network.Value.TxBytes;
            }
        }

        return new ContainerStatMessage () { MemoryUsage = memoryUsage, MemoryLimit = memoryLimit, CpuUsage = cpuUsage, RxBytes = rxBytes, TxBytes = txBytes };
    }
    private static bool IsContainerOffline(string action) => action == "stop" || action == "pause" || action == "destroy" || action == "create";

    public async Task HandleEvent(EventMessage @event, CancellationToken cancellationToken)
    {
        if (@event.Action == "kill" || @event.Action == "die" || @event.Action.StartsWith("exec_") )
        {
            return;
        }

        ContainerInfoMessage container = new() { Id = @event.Actor.ID };
        ContainerStatMessage containerStat = IsContainerOffline(@event.Action) 
            ? new ContainerStatMessage() { CpuUsage = 0, MemoryLimit = 0, MemoryUsage = 0, RxBytes = 0, TxBytes = 0 } 
            : await GetStats(@event.Actor.ID, cancellationToken);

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

        var message = new ContainerEventMessage() 
        {
            Id = await cacheService.GetDaemonId(cancellationToken),
            Action = @event.Action,
            ContainerId = @event.Actor.ID,
            ContainerInfo = container
        };

        await client.ContainerEventAsync(message, cancellationToken: cancellationToken);
    }
}