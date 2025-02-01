using Citadel.Common;

namespace SDK.Mappers;

public static partial class ContainerMapper
{
    public static IEnumerable<ContainerMessage> Map(this ICollection<ContainerSummary> containers)
    => containers.Select(Map);

    public static ContainerMessage Map(this ContainerSummary container)
    {
        return new ContainerMessage()
        {
            Id = container.Id,
            Name = container.Names.ElementAt(0),
            Image = container.Image,
            State = container.State,
            Created = container.Created.Value,
            Ports = { container.Ports.Map() },
            Labels = { container.Labels },
            //Mounts = container.Mounts,
            //Networks = container.Networks
        };
    }

    public static IEnumerable<PortMessage> Map(this IEnumerable<Port> ports)
    => ports.Select(Map);

    public static PortMessage Map(this Port port) 
        => new ()
        {
            IP = port.IP ?? "",
            PrivatePort = port.PrivatePort,
            PublicPort = port.PublicPort ?? 0,
            Type = port.Type.ToString()
        };

}