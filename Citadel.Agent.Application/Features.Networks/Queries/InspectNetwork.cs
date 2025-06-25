using Citadel.Agent.Networks.V1;
using FluentValidation;
using Hosting.Common;
using Hosting.DockerClient;
using LightResults;
using Mediator;
using Refit;
using Hosting.DockerClient.Extensions;

namespace Application.Features.Networks.Queries;

public sealed record InspectNetwork (string Id) : IQuery<Result<InspectNetworkResponse>>
{
    internal class Validator : AbstractValidator<InspectNetwork>
    {
        public Validator()
        {
            RuleFor(s => s.Id).ValidHashId();
        }
    }
}

internal class InspectNetworkHandler(IDockerClient dockerClient) : IQueryHandler<InspectNetwork, Result<InspectNetworkResponse>>
{
    public async ValueTask<Result<InspectNetworkResponse>> Handle(InspectNetwork query, CancellationToken cancellationToken)
    {
        try
        {
            var response = await dockerClient.NetworkInspect(query.Id, null, null, cancellationToken: cancellationToken);
            return response.MapInspect();
        }
        catch (ApiException ex)
        {
            return ex.ToError<InspectNetworkResponse>();
        }
        catch (Exception ex)
        {
            return Result.Failure<InspectNetworkResponse>(ex.Message);
        }
    }
}

internal static partial class MappingExtensions
{

    public static InspectNetworkResponse MapInspect(this Hosting.DockerClient.Network network)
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
            Ingress = network.Ingress ?? false,
            Internal = network.Internal ?? false,
            EnableIPv4 = network.EnableIPv4 ?? false,
            EnableIPv6 = network.EnableIPv6 ?? false,
            Attachable = network.Attachable ?? false,
            ConfigOnly = network.ConfigOnly ?? false,
            ConfigFrom = network.ConfigFrom?.Network,
            Ipam = network.IPAM?.Map() ?? new IPAMMessage(),
            Containers = { network.Containers?.ToDictionary(c => c.Key, c => c.Value.Map()) ?? [] },
            Peers = { network.Peers?.Select(Map) ?? [] },
        };
    }

    public static NetworkContainerMessage Map(this NetworkContainer networkContainer)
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

    public static PeerInfoMessage Map(this PeerInfo peerInfo)
    {
        return new PeerInfoMessage
        {
            Name = peerInfo.Name,
            Ip = peerInfo.IP,
        };
    }
}
