using Agent.Server.Images;
using Grpc.Core;
using Hosting.Extensions;
using Mediator;
using Microsoft.Extensions.Logging;
using SDK.Features.Images.Commands;
using SDK.Features.Images.Queries;
using SDK.Features.Networks.Queries;
using SDK.Mappers;

namespace SDK.Services;

/// <summary>
/// Grpc service to manage docker images
/// </summary>
internal class ImagesGrpcService(IMediator mediator, ILogger<ImagesGrpcService> logger) : Images.ImagesBase
{
    public override async Task<ImageListReply> GetAll(ListImagesMessage request, ServerCallContext context)
    {
        var reply = await mediator.Send(new ListImages(), context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(reply, ImageMapper.Map);
    }

    public override async Task PullImage(PullImageMessage request, IServerStreamWriter<PullImageReply> responseStream, ServerCallContext context)
    {
        try
        {
            var pullImageStream = new PullImageStream(request.FromImage, request.FromSrc, request.Repo, request.Auth, request.Tag, request.Changes ?? []);
            await foreach (var reply in mediator.CreateStream(pullImageStream, context.CancellationToken))
            {
                await responseStream.WriteAsync(reply, context.CancellationToken);
                await Task.Delay(100, context.CancellationToken);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Message}", ex.Message);
            await responseStream.WriteAsync(new PullImageReply { ErrorMessage = ex.Message }, context.CancellationToken);
        }
    }

    public override async Task<DeleteImagesReply> Delete(DeleteImagesMessage request, ServerCallContext context)
    {
        var reply = await mediator.Send(new DeleteImages([.. request.Ids], request.Force, request.Noprune), context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(reply, v => v);
    }

    public override async Task<InspectImageReply> Inspect(InspectImageMessage request, ServerCallContext context)
    {
        var response = await mediator.Send(new InspectImage(request.Id), context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(response, v => v);
    }
}