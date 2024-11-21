using Contracts.Broker.EventMessaging.Publisher;
using Contracts.Broker.Models;
using Microsoft.Extensions.Logging;
using Quartz;
using SDK.Helpers;
using SDK.Mappers;
using SDK.Services;

namespace SDK.JobTasks;

/// <summary>
/// A background job that fetches the containers info and publish them to the bus
/// </summary>
internal sealed class ContainersInfoJob(IDockerClient dockerClient, IPublisher publisher, ICacheService cacheService, ILogger<ContainersInfoJob> logger) : IJob
{
    public static readonly JobKey JobKey = new (nameof(ContainersInfoJob), "Containers");

    /// <inheritdoc />
    public async ValueTask Execute(IJobExecutionContext context)
    {
        try
        {
            ContainersInfoMessage message = new()
            {
                CreatedAtUtc = DateTime.UtcNow,
                ID = await cacheService.GetDaemonId(context.CancellationToken),
                ContainerListMessages = ContainersMapper.ResponseToMessage(await dockerClient.ContainerList(true, null, null, null, context.CancellationToken))
            };

            // Get the Cpu and memory usage for running containers
            await Parallel.ForEachAsync(message.ContainerListMessages.Where(s => s.State == Constants.ContainerStatRunning), async (container, token) =>
            {
                await GetContainerStat(container, context.CancellationToken);
            });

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

    /// <summary>
    /// Set the container stat (Cpu and memory usage)
    /// </summary>
    private async Task GetContainerStat(ContainerListMessage container, CancellationToken cancellationToken)
    {
        ContainerStatsResponse response = await dockerClient.ContainerStats(container.Id, false, false, cancellationToken);
        if (response.MemoryStats.Stats is null) return;

        container.ContainerStat = new ();
        // Calculate the memory usage of the container
        double usedMemory = response.MemoryStats.Usage - response.MemoryStats.Stats["cache"];
        double availableMemory = response.MemoryStats.Limit;
        container.ContainerStat.MemoryUsage = (usedMemory / availableMemory) * 100.0;
        container.ContainerStat.MemoryLimit = availableMemory;

        // Calculate the cpu usage of the container
        double cpuDelta = response.CPUStats.CPUUsage.TotalUsage - response.PreCPUStats.CPUUsage.TotalUsage;
        var systemCpuDelta = response.CPUStats.SystemUsage - response.PreCPUStats.SystemUsage;
        double numberCpus = response.CPUStats.OnlineCPUs;
        container.ContainerStat.CpuUsage = (cpuDelta / systemCpuDelta) * numberCpus * 100.0;

        // Calculate the network usage
        foreach (var network in response.Networks)
        {
            container.ContainerStat.RxBytes += network.Value.RxBytes;
            container.ContainerStat.TxBytes += network.Value.TxBytes;
        }
        container.ContainerStat.CreatedAtUtc = DateTime.UtcNow;
    }
}