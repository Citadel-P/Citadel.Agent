using Hosting.Common.ErrorTypes;
using LightResults;
using Mediator;

namespace SDK.Features.Images.Queries;

public sealed record ListImages(): IQuery<Result<IEnumerable<ImageSummary>>>;

internal class ListImagesHandler(IDockerClient dockerClient) : IQueryHandler<ListImages, Result<IEnumerable<ImageSummary>>>
{
    public async ValueTask<Result<IEnumerable<ImageSummary>>> Handle(ListImages query, CancellationToken cancellationToken)
    {
        try
        {
            var images = await dockerClient.ImageList(all: true, filters: null, shared_size: null, digests: null, cancellationToken: cancellationToken);
            return images.ToList();
        }
        catch (Exception ex) 
        {
            return Result.Failure<IEnumerable<ImageSummary>>(new InternalServerError(ex.Message));
        }
    }
}