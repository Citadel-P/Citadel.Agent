using System.Runtime.InteropServices;
using Hosting.Common.ErrorTypes;
using LightResults;
using Mediator;
using Refit;
using SDK.Helpers;

namespace SDK.Features.Images.Queries;

public sealed record ListImages() : IQuery<Result<IEnumerable<ImageSummary>>>;

internal class ListImagesHandler(IDockerClient dockerClient) : IQueryHandler<ListImages, Result<IEnumerable<ImageSummary>>>
{
    public async ValueTask<Result<IEnumerable<ImageSummary>>> Handle(ListImages query, CancellationToken cancellationToken)
    {
        try
        {
            var imagesTask = dockerClient.ImageList(all: true, filters: null, shared_size: null, digests: null, manifests: null, cancellationToken: cancellationToken);
            var containersTask = dockerClient.ContainerList(true, null, null, null, cancellationToken);

            // Wait for both tasks to complete
            await Task.WhenAll(imagesTask, containersTask).ConfigureAwait(false);

            var images = imagesTask.Result;
            var containers = containersTask.Result;

            // Pre-size the dictionary to avoid resizing and rehashing
            var containerCounts = new Dictionary<string, int>(containers.Count);

            // Single-pass container aggregation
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
            return images.ToList();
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