using Citadel.Server.Gplatform;
using Riok.Mapperly.Abstractions;

namespace SDK.Mappers;

[Mapper]
public static partial class SystemInfoMapper
{
    public static partial SystemInfoMessage ResponseToMessage(SystemInfo response);
}