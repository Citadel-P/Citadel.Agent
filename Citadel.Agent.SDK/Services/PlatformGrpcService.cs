using Agent.Server.GPlatform;
using Citadel.Common;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;

namespace SDK.Services;

internal class PlatformGrpcService(IPlatformService systemInfoService) : gPlatform.gPlatformBase
{
    public override async Task<PlatformInfoMessage> GetPlatformInfo(Empty request, ServerCallContext context)
    {
        var systemInfo = await systemInfoService.GetPlatformInfo(context.CancellationToken);
        return systemInfo;
    }
}
