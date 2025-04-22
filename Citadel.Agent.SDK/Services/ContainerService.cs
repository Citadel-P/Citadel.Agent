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
            var memoryUsage = response.MemoryStats.Usage - cache ?? 0d;
            var memoryLimit = response.MemoryStats.Limit ?? 0d;

            // Calculate CPU usage
            var cpuDelta = (response.CpuStats.CpuUsage.TotalUsage - response.PrecpuStats.CpuUsage.TotalUsage) ?? 0d;
            var systemCpuDelta = (response.CpuStats.SystemCpuUsage - response.PrecpuStats.SystemCpuUsage) ?? 0d;
            var numberCpus = response.CpuStats.OnlineCpus ?? 0d;
            var cpuUsage = Math.Round((cpuDelta / systemCpuDelta) * numberCpus * 100.0, 2);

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