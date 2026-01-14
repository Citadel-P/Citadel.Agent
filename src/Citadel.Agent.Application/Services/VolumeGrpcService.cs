using Application.Mappers;
using Citadel.Volumes.V1;
using Citadel.SharedModels.V1;
using Grpc.Core;
using Hosting.DockerClient.Models.Volumes;
using Hosting.DockerClient.Services;
using Hosting.Extensions;

namespace Application.Services;

/// <summary>
/// gRPC service to manage Docker volumes
/// </summary>
internal class VolumeGrpcService(IVolumeService volumeService) : VolumeService.VolumeServiceBase
{
    public override async Task<ListVolumesResponse> List(ListVolumesRequest request, ServerCallContext context)
    {
        var result = await volumeService.ListAsync(new ListVolumesCommand(request.Dangling, request.Driver, request.Name), context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(result, VolumeMappers.Map);
    }

    public override async Task<VolumeResponse> Create(CreateVolumeRequest request, ServerCallContext context)
    {
        var result = await volumeService.CreateAsync(new CreateVolumeCommand(request.Name, request.Driver, request.Options, request.Labels), context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(result, VolumeMappers.Map);
    }

    public override async Task<VolumeResponse> Inspect(InspectVolumeRequest request, ServerCallContext context)
    {
        var result = await volumeService.InspectAsync(request.Name, context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(result, VolumeMappers.Map);
    }

    public override async Task<RemoveVolumeResponse> Remove(RemoveVolumeRequest request, ServerCallContext context)
    {
        var result = await volumeService.DeleteAsync(new DeleteVolumeCommand([.. request.Names], request.Force), context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(result, VolumeMappers.Map);
    }

}
