using System.Text.Json;
using Agent.Server.Networks;
using LightResults;
using Mediator;
using Refit;
using SDK.Helpers;

namespace SDK.Features.Networks.Queries;

public sealed record ListNetworks(bool? Dangling = true, string Driver = null, string Id = null, string Name = null) : IQuery<Result<ListNetworksReply>>;

internal sealed class ListNetworksHandler(IDockerClient dockerClient) : IQueryHandler<ListNetworks, Result<ListNetworksReply>>
{
    public async ValueTask<Result<ListNetworksReply>> Handle(ListNetworks query, CancellationToken cancellationToken)
    {
        try
        {
            var filtersDict = new Dictionary<string, List<string>>();

            if (query.Dangling.HasValue)
            {
                filtersDict["dangling"] = [query.Dangling.Value.ToString().ToLower()];
            }
            if (!string.IsNullOrEmpty(query.Driver))
            {
                filtersDict["driver"] = [query.Driver];
            }
            if (!string.IsNullOrEmpty(query.Id))
            {
                filtersDict["id"] = [query.Id];
            }
            if (!string.IsNullOrEmpty(query.Name))
            {
                filtersDict["name"] = [query.Name];
            }

            string filters = filtersDict.Count > 0 ? JsonSerializer.Serialize(filtersDict) : null;

            var response = await dockerClient.NetworkList(filters, cancellationToken);
            return new ListNetworksReply { Networks = { response.OrderByDescending(c => c.Created).ToList().Map() } };
        }
        catch (ApiException ex)
        {
            return ex.ToError<ListNetworksReply>();
        }
        catch (Exception ex)
        {
            return Result.Failure<ListNetworksReply>(ex.Message);
        }
    }
}

internal static class MappingExtensions
{
    public static List<NetworkMessage> Map(this ICollection<Network> networks)
        => [.. networks.Select(Map)];

    public static NetworkMessage Map(this Network network)
    {
        return new NetworkMessage
        {
            Id = network.Id,
            Name = network.Name,
            Driver = network.Driver,
            Scope = network.Scope,
            Created = network.Created,
            Labels = { network.Labels ?? new Dictionary<string, string>() },
            Options = { network.Options ?? new Dictionary<string, string>() },
            Ingress = network.Ingress ?? false,
            Internal = network.Internal ?? false,
            EnableIPv4 = network.EnableIPv4 ?? false,
            EnableIPv6 = network.EnableIPv6 ?? false,
            Attachable = network.Attachable ?? false,
            ConfigOnly = network.ConfigOnly ?? false,
            ConfigFrom = network.ConfigFrom?.Network,
            Ipam = network.IPAM?.Map() ?? new IPAMMessage(),
        };
    }

    public static IPAMMessage Map(this IPAM ipam)
    {
        return new IPAMMessage
        {
            Driver = ipam.Driver,
            Config = { ipam.Config?.Map() ?? [] },
            Options = { ipam.Options ?? new Dictionary<string, string>() },
        };
    }
    public static List<IPAMConfigMessage> Map(this ICollection<IPAMConfig> configs)
        => [.. configs.Select(Map)];

    public static IPAMConfigMessage Map(this IPAMConfig config)
    {
        return new IPAMConfigMessage
        {
            Subnet = config.Subnet,
            Gateway = config.Gateway,
            IpRange = config.IPRange,
        };
    }
}