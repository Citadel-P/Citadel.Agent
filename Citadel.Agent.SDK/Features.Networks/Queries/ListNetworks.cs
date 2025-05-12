using System.Collections.Concurrent;
using System.Linq;
using System.Text.Json;
using System.Threading;
using Agent.Server.Networks;
using LightResults;
using Mediator;
using Refit;
using SDK.Helpers;
using SDK.Serializer;

namespace SDK.Features.Networks.Queries;

public sealed record ListNetworks(bool? Dangling = null, string Driver = null, string Id = null, string Name = null) : IQuery<Result<ListNetworksReply>>;

internal sealed class ListNetworksHandler(IDockerClient dockerClient) : IQueryHandler<ListNetworks, Result<ListNetworksReply>>
{
    private static readonly ParallelOptions DefaultParallelOptions = new()
    {
        MaxDegreeOfParallelism = 4
    };

    public async ValueTask<Result<ListNetworksReply>> Handle(ListNetworks query, CancellationToken cancellationToken)
    {
        try
        {
            var networks = await GetNetworks(query, cancellationToken);
            var networkMessages = networks.Map().OrderByDescending(c => c.Created).ToArray();

            await UpdateNetworkUsageStatus(networkMessages, cancellationToken);
            return new ListNetworksReply { Networks = { networkMessages } };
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

    private async Task UpdateNetworkUsageStatus(NetworkMessage[] networkMessages, CancellationToken cancellationToken)
    {
        DefaultParallelOptions.CancellationToken = cancellationToken ;
        await Parallel.ForEachAsync(networkMessages, DefaultParallelOptions, async (network, ct) =>
        {
            var result = await dockerClient.NetworkInspect(network.Id, null, null, cancellationToken: ct);
            network.InUse = result.Containers.Any();
        });
    }

    private async Task<ICollection<Network>> GetNetworks(ListNetworks query, CancellationToken cancellationToken)
    {
        Dictionary<string, List<string>> filters = [];
        if (query.Dangling.HasValue)
        {
            filters["dangling"] = [query.Dangling.Value.ToString().ToLower()];
        }
        if (!string.IsNullOrEmpty(query.Driver))
        {
            filters["driver"] = [query.Driver];
        }
        if (!string.IsNullOrEmpty(query.Id))
        {
            filters["id"] = [query.Id];
        }
        if (!string.IsNullOrEmpty(query.Name))
        {
            filters["name"] = [query.Name];
        }

        string searchQuery = filters.Count > 0 ?
            JsonSerializer.Serialize(filters, FilterJsonContext.Default.DictionaryStringListString) :
            null;

        return await dockerClient.NetworkList(searchQuery, cancellationToken);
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