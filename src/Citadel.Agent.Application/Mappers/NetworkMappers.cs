using Citadel.Networks.V1;
using Citadel.SharedModels.V1;
using Hosting.DockerClient.Models.Networks;

namespace Application.Mappers;

internal static class NetworkMappers
{
    internal static ListNetworksResponse Map(this IEnumerable<NetworkResult> networks)
    {
        return new ListNetworksResponse
        {
            Networks = { networks.Select(Map).ToList() }
        };
    }

    internal static Network Map(this NetworkResult network)
    {
        return new Network
        {
            Id = network.Id,
            Name = network.Name,
            InUse = network.InUse,
            Driver = network.Driver,
            Scope = network.Scope,
            EnableIPv4 = network.EnableIPv4,
            EnableIPv6 = network.EnableIPv6,
            Internal = network.Internal,
            Attachable = network.Attachable,
            Ingress = network.Ingress,
            ConfigOnly = network.ConfigOnly,
            Created = network.CreatedAt,
            ConfigFrom = network.ConfigFromNetworkName ?? string.Empty,
            Ipam = network.Ipam?.Map() ?? new IPAMMessage(),
            Options = { network.Options ?? new Dictionary<string, string>() },
            Labels = { network.Labels ?? new Dictionary<string, string>() }
        };
    }

    internal static IPAMMessage Map(this Hosting.DockerClient.IPAM ipam)
    {
        return new IPAMMessage
        {
            Driver = ipam?.Driver,
            Options = { ipam?.Options ?? new Dictionary<string, string>() },
            Config = { ipam?.Config?.Select(c => new IPAMConfigMessage
            {
                Subnet = c.Subnet,
                Gateway = c.Gateway,
                IpRange = c.IPRange,
            }) ?? [] }
        };
    }

    internal static CreateNetworkResponse Map(this CreateNetworkResult network)
        => new() { Id = network.Id };

    internal static DeleteNetworkResponse Map(this DeleteNetworkResult _) => new ();

    internal static InspectNetworkResponse Map(this InspectNetworkResult network)
    {
        return new InspectNetworkResponse
        {
            Id = network.Id,
            Name = network.Name,
            Driver = network.Driver,
            Scope = network.Scope,
            Created = network.Created,
            Labels = { network.Labels ?? new Dictionary<string, string>() },
            Options = { network.Options ?? new Dictionary<string, string>() },
            Ingress = network.Ingress,
            Internal = network.Internal,
            EnableIPv4 = network.EnableIPv4,
            EnableIPv6 = network.EnableIPv6,
            Attachable = network.Attachable,
            ConfigOnly = network.ConfigOnly,
            ConfigFrom = network.ConfigFromNetworkName,
            Ipam = network.Ipam?.Map() ?? new IPAMMessage(),
            Containers = { network.Containers?.ToDictionary(c => c.Key, c => c.Value.Map()) ?? [] },
            Peers = { network.Peers?.Select(s => new PeerInfoMessage() { Ip = s.IP, Name = s.Name}) ?? [] },
        };
    }

    internal static NetworkContainerMessage Map(this Hosting.DockerClient.NetworkContainer networkContainer)
    {
        return new NetworkContainerMessage
        {
            Name = networkContainer.Name,
            EndpointId = networkContainer.EndpointID,
            MacAddress = networkContainer.MacAddress,
            IpPv4Address = networkContainer.IPv4Address,
            Ipv6Address = networkContainer.IPv6Address,
        };
    }

}
