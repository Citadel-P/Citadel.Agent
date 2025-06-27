using Citadel.Agent.Common.V1;
using Citadel.Agent.Platforms.V1;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using Hosting.Extensions;
using Microsoft.Extensions.Logging;
using Hosting.DockerClient.Services;
using Application.Mappers;

namespace Application.Services;

internal class PlatformGrpcService(
    IPlatformService platformService,
    IMonitorEventsService monitorEventsService,
    ILogger<PlatformGrpcService> logger) : PlatformService.PlatformServiceBase
{
    public override async Task<PlatformInfoResponse> GetPlatformInfo(Empty request, ServerCallContext context)
    {
        var result = await platformService.GetPlatformInfo(context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(result, SystemInfoMapper.Map);
    }

    public override async Task<CheckHealthResponse> CheckHealth(Empty request, ServerCallContext context)
    {
        var result = await platformService.HealthCheck(context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(result, SystemInfoMapper.Map);
    }

    public override async Task StreamPlatformStats(PlatformStatsRequest request, IServerStreamWriter<PlatformStatsResponse> responseStream, ServerCallContext context)
    {
        try
        {
            await foreach (var platform in platformService.StreamPlatformStatsAsync(request.FetchIntervalMs, context.CancellationToken))
            {
                await responseStream.WriteAsync(platform.Map(), context.CancellationToken);
            }
        }
        catch (Exception ex)
        {
            if (context.CancellationToken.IsCancellationRequested)
            {
                logger.LogInformation("Stream canceled");
            }
            else
            {
                logger.LogError(ex, "{Message}", ex.Message);
            }
        }
    }

    public override async Task StreamDaemonEvent(Empty request, IServerStreamWriter<DaemonEventResponse> responseStream, ServerCallContext context)
    {
        try
        {
            await foreach (var containerEvent in monitorEventsService.StreamEvents(context.CancellationToken))
            {
                if (containerEvent != null)
                {
                    await responseStream.WriteAsync(containerEvent.Map(), context.CancellationToken);
                }
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Message}", ex.Message);
        }
    }
}
