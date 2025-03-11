using Agent.Server.Images;
using Grpc.Core;
using Hosting.Extensions;
using Mediator;
using SDK.Features.Images.Queries;
using SDK.Mappers;

namespace SDK.Services;

/// <summary>
/// Grpc service to manage docker images
/// </summary>
internal class ImagesGrpcService(IMediator mediator) : Images.ImagesBase
{
    public override async Task<ImageListReply> GetAll(ListImagesMessage request, ServerCallContext context)
    {
        var reply = await mediator.Send(new ListImages(), context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(reply, ImageMapper.Map);
    }
}