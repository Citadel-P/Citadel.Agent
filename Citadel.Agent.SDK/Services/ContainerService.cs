using Citadel.Common;

namespace SDK.Services;

public interface IContainerService
{
    Task<ContainerStatMessage> GetStats(string containerId, CancellationToken cancellationToken);
}

internal class ContainerService(IDockerClient dockerClient) : IContainerService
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
}