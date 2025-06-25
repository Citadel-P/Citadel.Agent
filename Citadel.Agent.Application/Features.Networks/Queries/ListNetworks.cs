using System.Text.Json;
using Citadel.Agent.Networks.V1;
using Hosting.DockerClient;
using LightResults;
using Mediator;
using Refit;
using Hosting.DockerClient.Serializer;
using Hosting.DockerClient.Extensions;

namespace Application.Features.Networks.Queries;

public sealed record ListNetworks(bool? Dangling = null, string? Driver = null, string? Id = null, string? Name = null) : IQuery<Result<ListNetworksResponse>>;

internal sealed class ListNetworksHandler(IDockerClient dockerClient) : IQueryHandler<ListNetworks, Result<ListNetworksResponse>>
{
    private static readonly ParallelOptions DefaultParallelOptions = new()
    {
        MaxDegreeOfParallelism = 4
    };

    public async ValueTask<Result<ListNetworksResponse>> Handle(ListNetworks query, CancellationToken cancellationToken)
    {
        try
        {
            var networks = await GetNetworks(query, cancellationToken);
            var networkMessages = networks.Map().OrderByDescending(c => c.Created).ToArray();

            await UpdateNetworkUsageStatus(networkMessages, cancellationToken);
            return new ListNetworksResponse { Networks = { networkMessages } };
        }
        catch (ApiException ex)
        {
            return ex.ToError<ListNetworksResponse>();
        }
        catch (Exception ex)
        {
            return Result.Failure<ListNetworksResponse>(ex.Message);
        }
    }

    private async Task UpdateNetworkUsageStatus(Citadel.Agent.Networks.V1.Network[] networkMessages, CancellationToken cancellationToken)
    {
        DefaultParallelOptions.CancellationToken = cancellationToken ;
        await Parallel.ForEachAsync(networkMessages, DefaultParallelOptions, async (network, ct) =>
        {
            var result = await dockerClient.NetworkInspect(network.Id, null, null, cancellationToken: ct);
            network.InUse = result.Containers.Any();
        });
    }

    private async Task<ICollection<Hosting.DockerClient.Network>> GetNetworks(ListNetworks query, CancellationToken cancellationToken)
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

        var searchQuery = (filters != null && filters?.Count > 0)
            ? JsonSerializer.Serialize(filters, FilterJsonContext.Default.DictionaryStringListString) 
            : null;

        return await dockerClient.NetworkList(searchQuery, cancellationToken);
    }
}

internal static partial class MappingExtensions
{
    public static List<Citadel.Agent.Networks.V1.Network> Map(this ICollection<Hosting.DockerClient.Network> networks)
        => [.. networks.Select(Map)];

    public static Citadel.Agent.Networks.V1.Network Map(this Hosting.DockerClient.Network network)
    {
        return new Citadel.Agent.Networks.V1.Network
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