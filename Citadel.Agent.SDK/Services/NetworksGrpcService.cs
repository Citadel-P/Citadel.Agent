using Agent.Server.Networks;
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
internal class NetworksGrpcService(IMediator mediator, ILogger<NetworksGrpcService> logger) : Networks.NetworksBase
{
    public override async Task<CreateNetworkReply> Create(CreateNetworkMessage request, ServerCallContext context)
    {
        var response = await mediator.Send(new CreateNetwork(request), context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(response, v => v);
    }

    public override async Task<ListNetworksReply> ListNetworks(ListNetworksMessage request, ServerCallContext context)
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
