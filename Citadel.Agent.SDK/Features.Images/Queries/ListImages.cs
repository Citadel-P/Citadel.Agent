using Hosting.Common.ErrorTypes;
using LightResults;
using Mediator;

namespace SDK.Features.Images.Queries;

public sealed record ListImages() : IQuery<Result<IEnumerable<ImageSummary>>>;

internal class ListImagesHandler(IDockerClient dockerClient) : IQueryHandler<ListImages, Result<IEnumerable<ImageSummary>>>
{
    public async ValueTask<Result<IEnumerable<ImageSummary>>> Handle(ListImages query, CancellationToken cancellationToken)
    {
        try
        {
            var imagesTask = dockerClient.ImageList(all: true, filters: null, shared_size: null, digests: null, cancellationToken: cancellationToken);
            var containersTask = dockerClient.ContainerList(true, null, null, null, cancellationToken);

            await Task.WhenAll(imagesTask, containersTask).ConfigureAwait(false);

            var images = imagesTask.Result;
            var containers = containersTask.Result;

            var containerCounts = containers
                .GroupBy(c => c.ImageID)
                .ToDictionary(g => g.Key, g => g.Count());

            foreach (var image in images) 
            {
                image.Containers = containerCounts.TryGetValue(image.Id, out var count) ? count : 0;
            }

            return images.ToList();
        }
        catch (Exception ex)
        {
            return Result.Failure<IEnumerable<ImageSummary>>(new InternalServerError(ex.Message));
        }
    }
}