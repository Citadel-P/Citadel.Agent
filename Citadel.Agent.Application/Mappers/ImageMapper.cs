using Citadel.Agent.Images.V1;
using Hosting.DockerClient;

namespace Application.Mappers;

internal static class ImageMapper
{
    public static ListImageResponse Map(IEnumerable<ImageSummary> imageSummaries) => new() { Images = { imageSummaries.Select(Map) } };
    public static ImageReply Map(ImageSummary imageSummary) => new()
    {
        Id = imageSummary.Id,
        Created = imageSummary.Created,
        ParentId = imageSummary.ParentId,
        RepoDigests = { imageSummary.RepoDigests ?? [] },
        RepoTags = { imageSummary.RepoTags ?? [] },
        SharedSize = imageSummary.SharedSize,
        Size = imageSummary.Size,
        VirtualSize = imageSummary.VirtualSize ?? 0,
        Containers = imageSummary.Containers,
        Labels = { imageSummary.Labels ?? new Dictionary<string, string>() }
    };
}
