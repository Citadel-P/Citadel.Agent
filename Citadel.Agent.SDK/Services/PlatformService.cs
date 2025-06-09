using LightResults;
using Refit;
using SDK.Helpers;
using SDK.Mappers;
using Hosting.Common.ErrorTypes;
using Citadel.Agent.Common.V1;

namespace SDK.Services;

public interface IPlatformService
{
    Task<Result<PlatformInfoResponse>> GetPlatformInfo(CancellationToken cancellationToken);
}
internal class PlatformService(IDockerClient dockerClient, IContainerService containerService) : IPlatformService
{
    public async Task<Result<PlatformInfoResponse>> GetPlatformInfo(CancellationToken cancellationToken)
    {
        try
        {
            var sysInfo = await dockerClient.SystemInfo(cancellationToken);
            var networksTsk = dockerClient.NetworkList(null, cancellationToken);
            var volumesTsk = dockerClient.VolumeList(null, cancellationToken);
            var statsTsk = GetSystemStats(sysInfo.MemTotal, cancellationToken);

            var stats = await statsTsk;
            var networks = await networksTsk;
            var volumes = await volumesTsk;

            PlatformInfoResponse message = sysInfo.Map();
            message.Id = sysInfo.ID;
            message.AgentVersion = Constants.GetAssemblyVersion;
            message.PlatformStat = new PlatformStatMessage
            {
                MemoryUsage = stats.MemUsage ?? 0,
                CpuUsage = stats.CpuUsage ?? 0,
                RxBytes = stats.RxBytes ?? 0,
                TxBytes = stats.TxBytes ?? 0,
            };
            message.Created = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            message.NetworkCount = Convert.ToInt16(networks.Count);
            message.VolumeCount = Convert.ToInt16(volumes.Volumes.Count);

            return message;
        }
        catch (ApiException ex)
        {
            return ex.ToError<PlatformInfoResponse>();
        }
        catch (Exception ex)
        {
            return Result.Failure<PlatformInfoResponse>(new InternalServerError(ex.Message));
        }
    }

    private async Task<SystemStat> GetSystemStats(long? memTotal, CancellationToken cancellationToken)
    {
        double totalMemoryUsage = 0;
        double totalCpuUsage = 0;
        double totalRxBytes = 0;
        double totalTxBytes = 0;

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
        return new SystemStat(totalMemoryUsage, totalCpuUsage, totalRxBytes, totalTxBytes);
    }
}

public record SystemStat(double? MemUsage, double? CpuUsage, double? RxBytes, double? TxBytes);


