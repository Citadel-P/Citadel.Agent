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
internal sealed class ContainersInfoJob(
    IDockerClient dockerClient, 
    IPublisher publisher, 
    IContainerService containerService, 
    ICacheService cacheService, ILogger<ContainersInfoJob> logger) : IJob
{
    public static readonly JobKey JobKey = new (nameof(ContainersInfoJob), "Containers");

    /// <inheritdoc />
    public async ValueTask Execute(IJobExecutionContext context)
    {
        try
        {
            ContainerListMessage message = new()
            {
                Created = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                ID = await cacheService.GetDaemonId(context.CancellationToken),
                ContainersInfo = ContainerMapper.Map(await dockerClient.ContainerList(true, null, null, null, context.CancellationToken))
            };

            await Parallel.ForEachAsync(message.ContainersInfo.Where(s => s.State == Constants.ContainerStatRunning), async (container, token) =>
            {
                var stats = await containerService.GetStats(container.Id, context.CancellationToken);
                container.ContainerStat = new ContainerStatMessage()
                {
                    MemoryUsage = stats.MemoryUsage,
                    MemoryLimit = stats.MemoryLimit,
                    CpuUsage = stats.CpuUsage,
                    RxBytes = stats.RxBytes,
                    TxBytes = stats.TxBytes
                };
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

}