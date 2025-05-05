using System.Collections.Concurrent;
using System.Text.Json;
using Agent.Server.Networks;
using LightResults;
using Mediator;
using Refit;
using SDK.Helpers;

namespace SDK.Features.Networks.Queries;

public sealed record ListNetworks(bool? Dangling = null, string Driver = null, string Id = null, string Name = null) : IQuery<Result<ListNetworksReply>>;

internal sealed class ListNetworksHandler(IDockerClient dockerClient) : IQueryHandler<ListNetworks, Result<ListNetworksReply>>
{
    private static readonly Dictionary<string, List<string>> filtersDict = [];

    public async ValueTask<Result<ListNetworksReply>> Handle(ListNetworks query, CancellationToken cancellationToken)
    {
        try
        {
            var response = await GetNetworks(query, cancellationToken);
            var networks = new ConcurrentBag<NetworkMessage>(response.OrderByDescending(c => c.Created).ToList().Map());

            // Get the networks that are currently in use
            var parallelOptions = new ParallelOptions 
            { 
                CancellationToken = cancellationToken, 
                MaxDegreeOfParallelism = 4 
            };
            await Parallel.ForEachAsync(networks, parallelOptions, async (network, ct) =>
            {
                var result = await dockerClient.NetworkInspect(network.Id, null, null, cancellationToken: ct);
                networks.FirstOrDefault(network => network.Id == result.Id).InUse = result.Containers.Any();
            });
            return new ListNetworksReply { Networks = { networks } };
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
    private async Task<ICollection<Network>> GetNetworks(ListNetworks query, CancellationToken cancellationToken)
    {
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

        return await dockerClient.NetworkList(filters, cancellationToken);
    }

}

internal static partial class MappingExtensions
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