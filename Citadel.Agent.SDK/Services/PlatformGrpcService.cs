using Agent.Server.GPlatform;
using Citadel.Common;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;

namespace SDK.Services;

internal class PlatformGrpcService(ISystemInfoService systemInfoService) : gPlatform.gPlatformBase
{
    public override async Task<SystemInfoMessage> GetSystemInfo(Empty request, ServerCallContext context)
    {
        var systemInfo = await systemInfoService.GetSystemInfo(context.CancellationToken);
        return systemInfo;
    }
}
