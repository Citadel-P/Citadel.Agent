using Citadel.Common;
using Refit;
using SDK.Helpers;
using SDK.Mappers;

namespace SDK.Services;

public interface IPlatformService
{
    Task<PlatformInfoMessage> GetPlatformInfo(CancellationToken cancellationToken);
}
internal class PlatformService(IDockerClient dockerClient, IContainerService containerService) : IPlatformService
{
    public async Task<PlatformInfoMessage> GetPlatformInfo(CancellationToken cancellationToken)
    {
        var sysInfo = await dockerClient.SystemInfo(cancellationToken);
        var networks = dockerClient.NetworkList(null, cancellationToken);
        var volumes = dockerClient.VolumeList(null, cancellationToken);
        var stats = GetSystemStats(sysInfo.MemTotal, cancellationToken);

        await Task.WhenAll(stats, networks, volumes);

        PlatformInfoMessage message = SystemInfoMapper.ResponseToMessage(sysInfo);
        message.Id = sysInfo.ID;
        message.AgentVersion = Constants.GetAssemblyVersion;
        message.MemoryUsage = stats.Result.MemUsage ?? 0;
        message.CpuUsage = stats.Result.CpuUsage ?? 0;
        message.RxBytes = stats.Result.RxBytes ?? 0;
        message.TxBytes = stats.Result.TxBytes ?? 0;
        message.Created = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        message.NetworksCount = Convert.ToInt16(networks.Result.Count);
        message.VolumesCount = Convert.ToInt16(volumes.Result.Volumes.Count);

        return message;
    }

    private async Task<SystemStat> GetSystemStats(long? memTotal, CancellationToken cancellationToken)
    {
        double totalMemoryUsage = 0;
        double totalCpuUsage = 0;
        double totalRxBytes = 0;
        double totalTxBytes = 0;

        try
        {
            // Fetch containers
            var containers = await dockerClient.ContainerList(null, null, null, null, cancellationToken);

            // Process containers in parallel
            var results = await Task.WhenAll(containers.Select(async container =>
            {
                var statsResult = await containerService.GetStats(container.Id, cancellationToken);
                if (statsResult.IsSuccess(out var stats))
                {
                    return new SystemStat(
                        (stats.MemoryUsage / memTotal) * 100.0 ?? 0,
                        stats.CpuUsage,
                        stats.RxBytes,
                        stats.TxBytes
                    );
                }
                return new SystemStat(0, 0, 0, 0);
            }));

            // Aggregate results
            foreach (var result in results)
            {
                totalMemoryUsage += result.MemUsage ?? 0;
                totalCpuUsage += result.CpuUsage ?? 0;
                totalRxBytes += result.RxBytes ?? 0;
                totalTxBytes += result.TxBytes ?? 0;
            }
        }
        catch (ApiException ex)
        {
            Console.Error.WriteLine($"Docker API error: {ex.Message}");
        }

        return new SystemStat(totalMemoryUsage, totalCpuUsage, totalRxBytes, totalTxBytes);
    }
}

public record SystemStat(double? MemUsage, double? CpuUsage, double? RxBytes, double? TxBytes);
