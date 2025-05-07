using Agent.Server.Volumes;
using Grpc.Core;
using Hosting.Extensions;
using Mediator;
using SDK.Features.Networks.Queries;
using SDK.Features.Volumes.Commands;
using SDK.Features.Volumes.Queries;

namespace SDK.Services;

/// <summary>
/// Grpc service to manage docker volumes
/// </summary>
internal class VolumesGrpcService(IMediator mediator) : Volumes.VolumesBase
{
    public override async Task<VolumeListReply> List(VolumeListMessage request, ServerCallContext context)
    {
        var reply = await mediator.Send(new ListVolumes(request.Dangling, request.Driver, request.Name), context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(reply, v => v);
    }

    public override async Task<VolumeReply> Create(CreateVolumeMessage request, ServerCallContext context)
    {
        var response = await mediator.Send(new CreateVolume(request), context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(response, v => v);
    }

    public override async Task<RemoveVolumeReply> Remove(RemoveVolumeMessage request, ServerCallContext context)
    {
        var reply = await mediator.Send(new DeleteVolume([.. request.Names], request.Force), context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(reply, v => v);
    }

    public override async Task<VolumeReply> Inspect(InspectVolumeMessage request, ServerCallContext context)
    {
        var response = await mediator.Send(new InspectVolume(request.Name), context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(response, v => v);
    }
}
