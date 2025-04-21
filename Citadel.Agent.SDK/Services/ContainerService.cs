using System.Net;
using Citadel.Common;
using Hosting.Common.ErrorTypes;
using LightResults;
using Refit;

namespace SDK.Services;

public interface IContainerService
{
    Task<Result<ContainerStatMessage>> GetStats(string containerId, CancellationToken cancellationToken);
}

internal class ContainerService(IDockerClient dockerClient) : IContainerService
{
    public async Task<Result<ContainerStatMessage>> GetStats(string containerId, CancellationToken cancellationToken)
    {
        try
        {
            // Fetch container stats
            var response = await dockerClient.ContainerStats(containerId, false, false, cancellationToken).ConfigureAwait(false);

            // Calculate memory usage
            var cache = response.MemoryStats.Stats?.TryGetValue("cache", out var cacheValue) == true ? cacheValue : 0;
            var memoryUsage = response.MemoryStats.Usage - cache;
            var memoryLimit = response.MemoryStats.Limit;

            // Calculate CPU usage
            double cpuDelta = response.CPUStats.CPUUsage.TotalUsage - response.PreCPUStats.CPUUsage.TotalUsage;
            double systemCpuDelta = response.CPUStats.SystemUsage - response.PreCPUStats.SystemUsage;
            double numberCpus = response.CPUStats.OnlineCPUs;
            double cpuUsage = Math.Round((cpuDelta / systemCpuDelta) * numberCpus * 100.0, 2);

            // Calculate network usage
            long rxBytes = 0, txBytes = 0;
            if (response.Networks != null)
            {
                foreach (var network in response.Networks.Values)
                {
                    rxBytes += network.RxBytes;
                    txBytes += network.TxBytes;
                }
            }

            // Return the result
            return Result.Success(new ContainerStatMessage
            {
                MemoryUsage = memoryUsage,
                MemoryLimit = memoryLimit,
                CpuUsage = cpuUsage,
                RxBytes = rxBytes,
                TxBytes = txBytes
            });
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return Result.Failure<ContainerStatMessage>(new NotFoundError(ex.Message));
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.Conflict)
        {
            return Result.Failure<ContainerStatMessage>(new ConflictError(ex.Message));
        }
    }
}