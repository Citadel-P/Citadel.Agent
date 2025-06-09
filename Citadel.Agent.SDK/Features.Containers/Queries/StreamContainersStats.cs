using System.Runtime.CompilerServices;
using System.Buffers;
using LightResults;
using Mediator;
using Microsoft.Extensions.Logging;
using SDK.Services;
using Citadel.Agent.Containers.V1;
using Citadel.Agent.Common.V1;

namespace SDK.Features.Containers.Queries;

public sealed record StreamContainersStats(int IntervalMs = 10_000) : IStreamCommand<ContainerStatsReply>;

internal sealed class StreamContainersStatsHandler(
    IDockerClient dockerClient,
    IContainerService containerService,
    ILogger<StreamContainersStatsHandler> logger) 
    : IStreamCommandHandler<StreamContainersStats, ContainerStatsReply>
{
    private static readonly ParallelOptions _parallelOptions = new()
    {
        MaxDegreeOfParallelism = 4,
    };

    public async IAsyncEnumerable<ContainerStatsReply> Handle(StreamContainersStats command, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var containers in StreamContainersStatsAsync(command.IntervalMs, cancellationToken))
        {
            yield return containers;
        }
    }

    private async IAsyncEnumerable<ContainerStatsReply> StreamContainersStatsAsync(int intervalMs, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            var reply = new ContainerStatsReply();
            try
            {
                var runningContainers = (await dockerClient.ContainerList(false, null, null, null, cancellationToken).ConfigureAwait(false)).ToArray();

                // Pre-allocate array
                var resultsPool = ArrayPool<Result<ContainerStatMessage>>.Shared;
                var results = resultsPool.Rent(runningContainers.Length);

                try
                {
                    _parallelOptions.CancellationToken = cancellationToken;

                    await Parallel.ForEachAsync(runningContainers, _parallelOptions, async (container, token) =>
                    {
                        var index = Array.IndexOf(runningContainers, container);
                        var statsResult = await containerService.GetStats(container.Id, token);
                        results[index] = statsResult;
                    });

                    for (int i = 0; i < runningContainers.Length; i++)
                    {
                        if (results[i].IsSuccess(out var stats))
                        {
                            reply.Containers[runningContainers[i].Id] = new ContainerStatMessage
                            {
                                MemoryUsage = stats.MemoryUsage,
                                MemoryLimit = stats.MemoryLimit,
                                CpuUsage = stats.CpuUsage,
                                RxBytes = stats.RxBytes,
                                TxBytes = stats.TxBytes
                            };
                        }
                    }
                }
                finally
                {
                    resultsPool.Return(results, clearArray: true);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "{Message}", ex.Message);
            }

            yield return reply;
            await Task.Delay(TimeSpan.FromMilliseconds(intervalMs), cancellationToken);
        }
        
    }
}

