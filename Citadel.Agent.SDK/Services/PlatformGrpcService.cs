using Citadel.Agent.Common.V1;
using Citadel.Agent.Platforms.V1;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using Hosting.Extensions;
using Mediator;
using Microsoft.Extensions.Logging;
using SDK.Features.System.Queries;

namespace SDK.Services;

internal class PlatformGrpcService(
    IMediator mediator, 
    IPlatformService systemInfoService,
    ILogger<PlatformGrpcService> logger) : Citadel.Agent.Platforms.V1.PlatformService.PlatformServiceBase
{
    public override async Task<PlatformInfoResponse> ListPlatformInfo(Empty request, ServerCallContext context)
    {
        var result = await systemInfoService.GetPlatformInfo(context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(result, v => v);
    }

    public override async Task<CheckHealthResponse> CheckHealth(Empty request, ServerCallContext context)
    {
        var result = await mediator.Send(new HealthCheck(), context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(result, v => v);
    }

    public override async Task StreamPlatformStats(PlatformStatsRequest request, IServerStreamWriter<PlatformStatsResponse> responseStream, ServerCallContext context)
    {
        try
        {
            await foreach (var platform in mediator.CreateStream(new StreamSystemStats(request.FetchIntervalMs), context.CancellationToken))
            {
                await responseStream.WriteAsync(platform, context.CancellationToken);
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
}
