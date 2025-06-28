using Application.Mappers;
using Citadel.Agent.Networks.V1;
using Grpc.Core;
using Hosting.DockerClient;
using Hosting.DockerClient.Models.Networks;
using Hosting.DockerClient.Services;
using Hosting.Extensions;

namespace Application.Services;

/// <summary>
/// Grpc service to manage docker networks
/// </summary>
internal class NetworkGrpcService(INetworkService networkService): NetworkService.NetworkServiceBase
{
    public override async Task<CreateNetworkResponse> Create(CreateNetworkRequest request, ServerCallContext context)
    {
        var command = new CreateNetworkCommand
        (
            Name: request.Name,
            Driver: request.Driver,
            Scope: request.Scope,
            Internal: request.Internal,
            Attachable: request.Attachable,
            Ingress: request.Ingress,
            EnableIPv6: request.EnableIPv6,
            EnableIPv4: request.EnableIPv4,
            ConfigOnly: request.ConfigOnly,
            ConfigFrom: !string.IsNullOrEmpty(request.ConfigFrom?.Network)? new ConfigFrom(request.ConfigFrom?.Network) : null,
            Ipam: request.Ipam is null ? null : new IPAM()
            {
                Driver = request.Ipam.Driver,
                Options = request.Ipam.Options.ToDictionary(),
                Config = [..request.Ipam.Config.Select(c => new IPAMConfig() { Gateway = c.Gateway, IPRange = c.IpRange, Subnet = c.Subnet })]
            },
            Options: request.Options.ToDictionary(),
            Labels: request.Labels.ToDictionary()
        );
        var response = await networkService.CreateAsync(command, context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(response, NetworkMappers.Map);
    }

    public override async Task<ListNetworksResponse> List(ListNetworksRequest request, ServerCallContext context)
    {
        var command = new ListNetworksCommand
        (
            Id: request.Id,
            Dangling: request.Dangling,
            Driver: request.Driver,
            Name: request.Name
        );
        var result = await networkService.ListAsync(command, context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(result, NetworkMappers.Map);
    }

    public override async Task<DeleteNetworkResponse> Delete(DeleteNetworkRequest request, ServerCallContext context)
    {
        var result = await networkService.DeleteAsync(new DeleteNetworkCommand(request.Ids), context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(result, NetworkMappers.Map);
    }

    public override async Task<InspectNetworkResponse> Inspect(InspectNetworkRequest request, ServerCallContext context)
    {
        var result = await networkService.InspectAsync(request.Id, context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(result, NetworkMappers.Map);
    }
}
