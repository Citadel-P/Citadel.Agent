using Gcontainers;
using Riok.Mapperly.Abstractions;

namespace SDK.Mappers;

[Mapper]
public static partial class ContainerMapper
{
    public static partial ContainerInfoMessage Map(ContainerSummary container);
    public static partial IList<ContainerInfoMessage> Map(ICollection<ContainerSummary> containers);
    public static partial IList<ContainerInfoMessage> Maps(ICollection<ContainerSummary> containers);
}