using Citadel.Agent.Networks.V1;
using Grpc.Core;
using Hosting.Extensions;
using Mediator;
using Microsoft.Extensions.Logging;
using SDK.Features.Networks.Commands;
using SDK.Features.Networks.Queries;

namespace SDK.Services;

/// <summary>
/// Grpc service to manage docker networks
/// </summary>
internal class NetworkGrpcService(IMediator mediator, ILogger<NetworkGrpcService> logger) : NetworkService.NetworkServiceBase
{
    public override async Task<CreateNetworkReply> Create(CreateNetworkMessage request, ServerCallContext context)
    {
        var response = await mediator.Send(new CreateNetwork(request), context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(response, v => v);
    }

    public override async Task<ListNetworksReply> List(ListNetworksMessage request, ServerCallContext context)
    {
        var response = await mediator.Send(new ListNetworks(request.Dangling, request.Driver, request.Id, request.Name), context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(response, v => v);
    }

    public override async Task<DeleteNetworkReply> Delete(DeleteNetworkMessage request, ServerCallContext context)
    {
        var response = await mediator.Send(new DeleteNetwork([.. request.Ids]), context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(response, v => v);
    }

    public override async Task<InspectNetworkReply> Inspect(InspectNetworkMessage request, ServerCallContext context)
    {
        var response = await mediator.Send(new InspectNetwork(request.Id), context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(response, v => v);
    }
}
