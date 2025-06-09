using Citadel.Agent.Common.V1;
using LightResults;
using Refit;
using SDK.Helpers;
using System.Collections.Concurrent;

namespace SDK.Services;

public interface IContainerService
{
    Task<Result<ContainerStatMessage>> GetStats(string containerId, CancellationToken cancellationToken);
}

internal class ContainerService(IDockerClient dockerClient) : IContainerService
{
    private readonly int cacheDuration = 10; // seconds 
    private readonly ConcurrentDictionary<string, CacheEntry> statsCache = new();

    private class CacheEntry
    {
        public ContainerStatMessage Value { get; set; }
        public DateTimeOffset Timestamp { get; set; }
    }

    public async Task<Result<ContainerStatMessage>> GetStats(string containerId, CancellationToken cancellationToken)
    {
        // Try to get a valid cached value
        if (statsCache.TryGetValue(containerId, out var entry))
        {
            if (DateTimeOffset.UtcNow - entry.Timestamp < TimeSpan.FromSeconds(cacheDuration))
            {
                return Result.Success(entry.Value);
            }
        }

        try
        {
            var response = await dockerClient.ContainerStats(containerId, false, false, cancellationToken).ConfigureAwait(false);

            var cache = response.MemoryStats.Stats?.TryGetValue("cache", out var cacheValue) == true ? cacheValue : 0;
            var memoryUsage = response.MemoryStats.Usage - cache ?? 0d;
            var memoryLimit = response.MemoryStats.Limit ?? 0d;

            var cpuDelta = (response.CpuStats.CpuUsage.TotalUsage - response.PrecpuStats.CpuUsage.TotalUsage) ?? 0d;
            var systemCpuDelta = (response.CpuStats.SystemCpuUsage - response.PrecpuStats.SystemCpuUsage) ?? 0d;
            var numberCpus = response.CpuStats.OnlineCpus ?? response.CpuStats.CpuUsage.PercpuUsage?.Count ?? 1;
            var cpuUsage = Math.Round((cpuDelta / systemCpuDelta) * numberCpus * 100.0, 2);

            long rxBytes = 0, txBytes = 0;
            if (response.Networks != null)
            {
                foreach (var network in response.Networks.Values)
                {
                    rxBytes += network.RxBytes;
                    txBytes += network.TxBytes;
                }
            }

            var statMessage = new ContainerStatMessage
            {
                MemoryUsage = IsValidNumber(memoryUsage) ? memoryUsage : 0,
                MemoryLimit = IsValidNumber(memoryLimit) ? memoryLimit : 0,
                CpuUsage = IsValidNumber(cpuUsage) ? cpuUsage : 0,
                RxBytes = IsValidNumber(rxBytes) ? rxBytes : 0,
                TxBytes = IsValidNumber(txBytes) ? txBytes : 0
            };

            // Update the cache
            statsCache[containerId] = new CacheEntry
            {
                Value = statMessage,
                Timestamp = DateTimeOffset.UtcNow
            };

            return Result.Success(statMessage);
        }
        catch (ApiException ex)
        {
            return ex.ToError<ContainerStatMessage>();
        }
    }

    private static bool IsValidNumber(double value)
    {
        return !double.IsNaN(value) && !double.IsInfinity(value);
    }
}