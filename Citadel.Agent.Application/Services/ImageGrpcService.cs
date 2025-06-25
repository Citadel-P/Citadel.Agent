using Citadel.Agent.Images.V1;
using Grpc.Core;
using Hosting.Extensions;
using Mediator;
using Microsoft.Extensions.Logging;
using Application.Features.Images.Commands;
using Application.Features.Images.Queries;
using Application.Mappers;

namespace Application.Services;

/// <summary>
/// Grpc service to manage docker images
/// </summary>
internal class ImageGrpcService(IMediator mediator, ILogger<ImageGrpcService> logger) : ImageService.ImageServiceBase
{
    public override async Task<ListImageResponse> List(ListImagesRequest request, ServerCallContext context)
    {
        var reply = await mediator.Send(new ListImages(), context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(reply, ImageMapper.Map);
    }

    public override async Task Pull(PullImageRequest request, IServerStreamWriter<PullImageResponse> responseStream, ServerCallContext context)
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
            await responseStream.WriteAsync(new PullImageResponse { ErrorMessage = ex.Message }, context.CancellationToken);
        }
    }

    public override async Task<DeleteImageResponse> Delete(DeleteImageRequest request, ServerCallContext context)
    {
        var reply = await mediator.Send(new DeleteImages([.. request.Ids], request.Force, request.Noprune), context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(reply, v => v);
    }

    public override async Task<InspectImageResponse> Inspect(InspectImageRequest request, ServerCallContext context)
    {
        var response = await mediator.Send(new InspectImage(request.Id), context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(response, v => v);
    }
}