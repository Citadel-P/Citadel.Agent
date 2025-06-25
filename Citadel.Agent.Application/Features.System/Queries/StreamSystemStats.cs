using System.Runtime.CompilerServices;
using Citadel.Agent.Platforms.V1;
using Mediator;
using Microsoft.Extensions.Logging;
using Hosting.DockerClient.Services;
using Application.Mappers;

namespace Application.Features.System.Queries;

public sealed record StreamSystemStats(int IntervalMs = 10_000) : IStreamCommand<PlatformStatsResponse>;

internal sealed class StreamSystemStatsHandler(IPlatformService platformService, ILogger<StreamSystemStatsHandler> logger) 
    : IStreamCommandHandler<StreamSystemStats, PlatformStatsResponse>
{
    public async IAsyncEnumerable<PlatformStatsResponse> Handle(StreamSystemStats command, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var platformStat in StreamPlatformStatsAsync(command.IntervalMs, cancellationToken))
        {
            yield return platformStat;
        }
    }

    private async IAsyncEnumerable<PlatformStatsResponse> StreamPlatformStatsAsync(int intervalMs, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            var reply = new PlatformStatsResponse();

            try
            {
                var platform = await platformService.GetPlatformInfo(cancellationToken);
                if (platform.IsSuccess(out var platformInfo))
                {
                    reply.Stat = platformInfo.PlatformStatistics?.Map();
                    reply.NetworkCount = platformInfo.NetworkCount;
                    reply.VolumeCount = platformInfo.VolumeCount;
                    reply.ContainerCount = platformInfo.ContainerCount;
                    reply.ContainersPaused = platformInfo.ContainersPaused;
                    reply.ContainersRunning = platformInfo.ContainersRunning;
                    reply.ContainersStopped = platformInfo.ContainersStopped;
                    reply.MemTotal = platformInfo.MemoryTotal;
                    reply.ImageCount = platformInfo.ImageCount;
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
