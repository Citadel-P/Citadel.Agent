using Citadel.Common;
using Riok.Mapperly.Abstractions;

namespace SDK.Mappers;

[Mapper]
public static partial class SystemInfoMapper
{
    public static partial PlatformInfoMessage ResponseToMessage(SystemInfo response);
}