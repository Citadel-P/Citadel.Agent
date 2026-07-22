using Application.Mappers;
using Citadel.Images.V1;
using Citadel.SharedModels.V1;
using Grpc.Core;
using Hosting.DockerClient.Models.Images;
using Hosting.DockerClient.Services;
using Hosting.Extensions;
using Microsoft.Extensions.Logging;

namespace Application.Services;

/// <summary>
/// Grpc service to manage docker images
/// </summary>
internal class ImageGrpcService(IImageService imageService, ILogger<ImageGrpcService> logger) : ImageService.ImageServiceBase
{
    public override async Task<ImageReply> Get(GetImageRequest request, ServerCallContext context)
    {
        var result = await imageService.GetAsync(request.Id, context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(result, ImageMappers.Map);
    }

    public override async Task<ListImageResponse> List(ListImagesRequest request, ServerCallContext context)
    {
        var result = await imageService.ListAsync(context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(result, ImageMappers.Map);
    }

    public override async Task<InspectImageResponse> Inspect(InspectImageRequest request, ServerCallContext context)
    {
        var response = await imageService.InspectAsync(request.Id, context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(response, ImageMappers.Map);
    }

    public override async Task<DeleteImageResponse> Delete(DeleteImageRequest request, ServerCallContext context)
    {
        var result = await imageService.DeleteAsync(new DeleteImageCommand([.. request.Ids], request.Force, request.Noprune), context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(result, ImageMappers.Map);
    }

    public override async Task<GetExposedPortsResponse> GetExposedPorts(GetExposedPortsRequest request, ServerCallContext context)
    {
        var result = await imageService.GetExposedPortsAsync(request.Id, context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(result, ImageMappers.Map);
    }

    public override async Task<HistoryImageResponse> History(HistoryImageRequest request, ServerCallContext context)
    {
        var result = await imageService.HistoryAsync(request.Id, context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(result, ImageMappers.Map);
    }

    public override async Task<DistributionInspectResponse> DistributionInspect(DistributionInspectRequest request, ServerCallContext context)
    {
        var result = await imageService.DistributionInspectAsync(request.ImageName, request.Auth, context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(result, ImageMappers.Map);
    }

    public override async Task<CheckBuildHostResponse> CheckBuildHost(Google.Protobuf.WellKnownTypes.Empty request, ServerCallContext context)
    {
        var result = await imageService.CheckBuildHostAsync(context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(result, ImageMappers.Map);
    }

    public override async Task Pull(PullImageRequest request, IServerStreamWriter<PullImageResponse> responseStream, ServerCallContext context)
    {
        try
        {
            var command = new PullImageStreamCommand(request.FromImage, request.FromSrc, request.Repo, request.Auth, request.Tag, request.Changes ?? []);
            await foreach (var stream in imageService.StreamPullImage(command, context.CancellationToken))
            {
                await responseStream.WriteAsync(stream.Map(), context.CancellationToken);
                await Task.Delay(100, context.CancellationToken);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Message}", ex.Message);
            await responseStream.WriteAsync(new PullImageResponse { ErrorMessage = ex.Message }, context.CancellationToken);
        }
    }

    public override async Task Build(BuildImageRequest request, IServerStreamWriter<ImageBuildResponse> responseStream, ServerCallContext context)
    {
        try
        {
            var command = new BuildImageStreamCommand(
                request.ContextDirectory,
                request.DockerfilePath,
                [.. request.Tags],
                request.BuildArgs.ToDictionary(kvp => kvp.Key, kvp => kvp.Value),
                request.Target,
                request.RegistryAuth,
                request.RegistryHost,
                TimeSpan.FromSeconds(Math.Max(1, request.TimeoutSeconds)),
                request.MaxLineBytes > 0 ? request.MaxLineBytes : 16_384,
                request.ContextArchive.Length > 0 ? request.ContextArchive.ToByteArray() : null,
                request.DockerfileArchivePath,
                [.. request.BuildSecrets.Select(static secret => new Hosting.DockerClient.Models.Images.BuildImageSecret(secret.Id, secret.Value))]);

            await foreach (var stream in imageService.StreamBuildImage(command, context.CancellationToken))
            {
                await responseStream.WriteAsync(stream.MapBuild(), context.CancellationToken);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Message}", ex.Message);
            await responseStream.WriteAsync(new ImageBuildResponse { ErrorMessage = ex.Message, Status = "error" }, context.CancellationToken);
        }
    }

    public override async Task Push(PushImageRequest request, IServerStreamWriter<ImageBuildResponse> responseStream, ServerCallContext context)
    {
        try
        {
            var command = new PushImageStreamCommand(request.ImageReference, request.RegistryAuth);
            await foreach (var stream in imageService.StreamPushImage(command, context.CancellationToken))
            {
                await responseStream.WriteAsync(stream.MapBuild(), context.CancellationToken);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Message}", ex.Message);
            await responseStream.WriteAsync(new ImageBuildResponse { ErrorMessage = ex.Message, Status = "error" }, context.CancellationToken);
        }
    }
}
