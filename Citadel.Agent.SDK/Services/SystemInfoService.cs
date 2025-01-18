using SDK.Mappers;
using SDK.Helpers;
using Citadel.Server.Gplatform;

namespace SDK.Services;

public interface ISystemInfoService
{
    Task<SystemInfoMessage> GetSystemInfo(CancellationToken cancellationToken);
}
internal class SystemInfoService(IDockerClient dockerClient, IContainerService containerService) : ISystemInfoService
{
    public async Task<SystemInfoMessage> GetSystemInfo(CancellationToken cancellationToken)
    {
        var sysInfo = await dockerClient.SystemInfo(cancellationToken);
        var networks = dockerClient.NetworkList(null, cancellationToken);
        var volumes = dockerClient.VolumeList(null, cancellationToken);
        var stats = GetSystemStats(sysInfo.MemTotal, cancellationToken);

        await Task.WhenAll(stats, networks, volumes);

        SystemInfoMessage message = SystemInfoMapper.ResponseToMessage(sysInfo);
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
        // Get the current running containers
        var containers = await dockerClient.ContainerList(null, null, null, null, cancellationToken);
        
        double? totalMemoryUsage = 0;
        double? totalCpuUsage = 0;
        double? totalRxBytes = 0;
        double? totalTxBytes = 0;

        // Get stats of the current container
        foreach (var container in containers)
        {
            var stats = await containerService.GetStats(container.Id, cancellationToken);
           
            // We calculate the memory of all containers, we don't care about the memlimit if it's set
            totalMemoryUsage += (stats.MemoryUsage / memTotal) * 100.0;
            totalCpuUsage += stats.CpuUsage;
            totalRxBytes += stats.RxBytes;
            totalTxBytes += stats.TxBytes;
        }

        return new (totalMemoryUsage, totalCpuUsage, totalRxBytes, totalTxBytes);
    }
}

public record SystemStat(double? MemUsage, double? CpuUsage, double? RxBytes, double? TxBytes);
