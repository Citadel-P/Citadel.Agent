using Riok.Mapperly.Abstractions;

namespace SDK.Mappers;

[Mapper]
public static partial class ContainerMapper
{
    public static partial ContainerInfoRequest Map(ContainerSummary container);
    public static partial IList<ContainerInfoRequest> Map(ICollection<ContainerSummary> containers);
}