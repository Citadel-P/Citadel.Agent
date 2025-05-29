using System.Runtime.CompilerServices;
using Agent.Server.GPlatform;
using Mediator;
using Microsoft.Extensions.Logging;
using SDK.Services;

namespace SDK.Features.System.Queries;

public sealed record StreamSystemStats(int IntervalMs = 10_000) : IStreamCommand<PlatformStatsReply>;

internal sealed class StreamSystemStatsHandler(
    IPlatformService platformService, 
    ILogger<StreamSystemStatsHandler> logger) : IStreamCommandHandler<StreamSystemStats, PlatformStatsReply>
{
    public async IAsyncEnumerable<PlatformStatsReply> Handle(StreamSystemStats command, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var platformStat in StreamPlatformStatsAsync(command.IntervalMs, cancellationToken))
        {
            yield return platformStat;
        }
    }

    private async IAsyncEnumerable<PlatformStatsReply> StreamPlatformStatsAsync(int intervalMs, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            var reply = new PlatformStatsReply();

            try
            {
                var platform = await platformService.GetPlatformInfo(cancellationToken);
                if (platform.IsSuccess(out var platformInfo))
                {
                    reply.Stat = platformInfo.PlatformStat;
                    reply.NetworksCount = platformInfo.NetworksCount;
                    reply.VolumesCount = platformInfo.VolumesCount;
                    reply.Containers = platformInfo.Containers;
                    reply.ContainersPaused = platformInfo.ContainersPaused;
                    reply.ContainersRunning = platformInfo.ContainersRunning;
                    reply.ContainersStopped = platformInfo.ContainersStopped;
                    reply.MemTotal = platformInfo.MemTotal;
                    reply.Images = platformInfo.Images;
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
