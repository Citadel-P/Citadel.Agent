using Agent.Server.GPlatform;
using Citadel.Common;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using Hosting.Extensions;

namespace SDK.Services;

internal class PlatformGrpcService(IPlatformService systemInfoService) : gPlatform.gPlatformBase
{
    public override async Task<PlatformInfoMessage> GetPlatformInfo(Empty request, ServerCallContext context)
    {
        var result = await systemInfoService.GetPlatformInfo(context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(result, v => v);
    }
}
