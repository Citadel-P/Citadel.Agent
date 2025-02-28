using Citadel.Common;
using Riok.Mapperly.Abstractions;

namespace SDK.Mappers;

[Mapper]
public static partial class SystemInfoMapper
{
    [MapProperty(nameof(SystemInfo.NCPU), nameof(PlatformInfoMessage.Ncpu), Use = nameof(MapNCPU))]
    public static partial PlatformInfoMessage ResponseToMessage(SystemInfo response);

    private static int MapNCPU(int count) => count;
}