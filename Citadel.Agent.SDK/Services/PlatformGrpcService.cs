using Agent.Server.GPlatform;
using Citadel.Common;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;

namespace SDK.Services;

internal class PlatformGrpcService(IPlatformService systemInfoService) : gPlatform.gPlatformBase
{
    public override Task<PlatformInfoMessage> GetPlatformInfo(Empty request, ServerCallContext context)
    {
        return systemInfoService.GetPlatformInfo(context.CancellationToken);
    }
}
