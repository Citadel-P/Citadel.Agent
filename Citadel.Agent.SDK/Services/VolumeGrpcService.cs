using Citadel.Agent.Volumes.V1;
using Grpc.Core;
using Hosting.Extensions;
using Mediator;
using SDK.Features.Volumes.Commands;
using SDK.Features.Volumes.Queries;

namespace SDK.Services;

/// <summary>
/// Grpc service to manage docker volumes
/// </summary>
internal class VolumeGrpcService(IMediator mediator) : VolumeService.VolumeServiceBase
{
    public override async Task<ListVolumeResponse> List(ListVolumeRequest request, ServerCallContext context)
    {
        var reply = await mediator.Send(new ListVolumes(request.Dangling, request.Driver, request.Name), context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(reply, v => v);
    }

    public override async Task<VolumeResponse> Create(CreateVolumeRequest request, ServerCallContext context)
    {
        var response = await mediator.Send(new CreateVolume(request), context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(response, v => v);
    }

    public override async Task<RemoveVolumeResponse> Remove(RemoveVolumeRequest request, ServerCallContext context)
    {
        var reply = await mediator.Send(new DeleteVolume([.. request.Names], request.Force), context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(reply, v => v);
    }

    public override async Task<VolumeResponse> Inspect(InspectVolumeRequest request, ServerCallContext context)
    {
        var response = await mediator.Send(new InspectVolume(request.Name), context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(response, v => v);
    }
}
