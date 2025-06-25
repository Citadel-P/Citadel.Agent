using System.Runtime.InteropServices;
using Hosting.Common.ErrorTypes;
using Hosting.DockerClient;
using LightResults;
using Mediator;
using Refit;
using Hosting.DockerClient.Extensions;

namespace Application.Features.Images.Queries;

public sealed record ListImages() : IQuery<Result<IEnumerable<ImageSummary>>>;

internal class ListImagesHandler(IDockerClient dockerClient) : IQueryHandler<ListImages, Result<IEnumerable<ImageSummary>>>
{
    public async ValueTask<Result<IEnumerable<ImageSummary>>> Handle(ListImages query, CancellationToken cancellationToken)
    {
        try
        {
            var imagesTask = dockerClient.ImageList(all: true, filters: null, shared_size: null, digests: null, manifests: null, cancellationToken: cancellationToken);
            var containersTask = dockerClient.ContainerList(true, null, null, null, cancellationToken);

            var images = await imagesTask;
            var containers = await containersTask;

            var containerCounts = new Dictionary<string, int>(containers.Count);

            foreach (var container in containers)
            {
                ref int count = ref CollectionsMarshal.GetValueRefOrAddDefault(containerCounts, container.ImageID, out _);
                count++;
            }

            // Modify images in-place without creating a new collection
            foreach (var image in images)
            {
                image.Containers = containerCounts.TryGetValue(image.Id, out var count) ? count : 0;
            }

            // Return the original collection without unnecessary copying
            return images.OrderByDescending(c => c.Created).ToList();
        }
        catch (ApiException ex)
        {
            return ex.ToError<IEnumerable<ImageSummary>>();
        }
        catch (Exception ex)
        {
            return Result.Failure<IEnumerable<ImageSummary>>(new InternalServerError(ex.Message));
        }
    }
}