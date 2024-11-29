using Quartz;
using Contracts.Broker.Models;
using Contracts.Broker.EventMessaging.Publisher;
using SDK.Helpers;
using Microsoft.Extensions.Logging;
using SDK.Mappers;

namespace SDK.JobTasks;

/// <summary>
/// A background job that fetches the system info and publish it to the bus
/// </summary>
internal sealed class SystemInfoJob(IDockerClient dockerClient, IPublisher publisher, ILogger<SystemInfoJob> logger) : IJob
{
    public static readonly JobKey JobKey = new(nameof(SystemInfoJob), "SystemInfo");
    
    /// <inheritdoc/>
    public async ValueTask Execute(IJobExecutionContext context)
    {
        try
        {
            // Get general system info
            var sysInfo = await dockerClient.SystemInfo(context.CancellationToken);
            var networks = dockerClient.NetworkList(null, context.CancellationToken);
            var volumes = dockerClient.VolumeList(null, context.CancellationToken);
            var stats = GetSystemStats(sysInfo.MemTotal, context.CancellationToken);

            await Task.WhenAll(stats, networks, volumes);

            SystemInfoMessage message = SystemInfoMapper.ResponseToMessage(sysInfo);
            message.AgentVersion = Constants.GetAssemblyVersion;
            message.MemoryUsage = stats.Result.memUsage ?? 0;
            message.CpuUsage = stats.Result.cpuUsage ?? 0;
            message.Created = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            message.NetworksCount = Convert.ToInt16(networks.Result.Count);
            message.VolumesCount = Convert.ToInt16(volumes.Result.Volumes.Count);

            await publisher.PublishAsync(message, context.CancellationToken);
        }
        catch (OperationCanceledException ex)
        {
            logger.LogInformation(ex, "Operation was canceled");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Message}", ex.Message);
        }
    }

    private async Task<(double? memUsage, double? cpuUsage)> GetSystemStats(long? memTotal, CancellationToken cancellationToken)
    {
        // Get the current running containers
        var containers = await dockerClient.ContainerList(false, null, null, null, cancellationToken);

        double? totalMemoryUsage = 0;
        double? totalCpuUsage = 0;

        // Get stats of the current container
        foreach (var container in containers)
        {
            var response = await dockerClient.ContainerStats(container.Id, false, true, cancellationToken);
            if (response.MemoryStats.Stats is null) continue;

            // Calculate the memory usage of the container
            double? usedMemory = response.MemoryStats.Usage - response.MemoryStats.Stats["cache"];
            // double availableMemory = response.MemoryStats.Limit;  // We calculate the memory of all containers, we don't care about the memlimit if it's set
            var memoryUsage = (usedMemory / memTotal) * 100.0;
            totalMemoryUsage += memoryUsage;

            // Calculate the Cpu usage of the container
            double cpuDelta = response.CPUStats.CPUUsage.TotalUsage - response.PreCPUStats.CPUUsage.TotalUsage;
            var systemCpuDelta = response.CPUStats.SystemUsage - response.PreCPUStats.SystemUsage;
            double numberCpus = response.CPUStats.OnlineCPUs;
            double cpuUsage = (cpuDelta / systemCpuDelta) * numberCpus * 100.0;
            totalCpuUsage += cpuUsage;
        }

        return (totalMemoryUsage, totalCpuUsage);
    }
}