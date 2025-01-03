using Riok.Mapperly.Abstractions;

namespace SDK.Mappers;

[Mapper]
public static partial class SystemInfoMapper
{
    public static partial SystemInfoRequest ResponseToMessage(SystemInfo response);
}