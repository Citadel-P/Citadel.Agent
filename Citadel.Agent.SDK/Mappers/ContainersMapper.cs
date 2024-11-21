using Contracts.Broker.Models;
using Riok.Mapperly.Abstractions;

namespace SDK.Mappers;

[Mapper]
public static partial class ContainersMapper
{
    public static partial IList<ContainerListMessage> ResponseToMessage(ICollection<ContainerSummary> containers);
}