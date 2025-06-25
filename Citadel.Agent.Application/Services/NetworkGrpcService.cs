using Citadel.Agent.Networks.V1;
using Grpc.Core;
using Hosting.Extensions;
using Mediator;
using Microsoft.Extensions.Logging;
using Application.Features.Networks.Commands;
using Application.Features.Networks.Queries;

namespace Application.Services;

/// <summary>
/// Grpc service to manage docker networks
/// </summary>
internal class NetworkGrpcService(IMediator mediator, ILogger<NetworkGrpcService> logger) : NetworkService.NetworkServiceBase
{
    public override async Task<CreateNetworkResponse> Create(CreateNetworkRequest request, ServerCallContext context)
    {
        var response = await mediator.Send(new CreateNetwork(request), context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(response, v => v);
    }

    public override async Task<ListNetworksResponse> List(ListNetworksRequest request, ServerCallContext context)
    {
        var response = await mediator.Send(new ListNetworks(request.Dangling, request.Driver, request.Id, request.Name), context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(response, v => v);
    }

    public override async Task<DeleteNetworkResponse> Delete(DeleteNetworkRequest request, ServerCallContext context)
    {
        var response = await mediator.Send(new DeleteNetwork([.. request.Ids]), context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(response, v => v);
    }

    public override async Task<InspectNetworkResponse> Inspect(InspectNetworkRequest request, ServerCallContext context)
    {
        var response = await mediator.Send(new InspectNetwork(request.Id), context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(response, v => v);
    }
}
