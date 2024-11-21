using Riok.Mapperly.Abstractions;

namespace SDK.Mappers;

[Mapper]
public static partial class EventMapper
{
    public static partial EventMessage ResponseToMessage(EventMessage message);
}