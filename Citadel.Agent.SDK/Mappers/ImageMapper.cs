using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Agent.Server.Images;

namespace SDK.Mappers;

internal static class ImageMapper
{
    public static ImageListReply Map(IEnumerable<ImageSummary> imageSummaries) => new() { Images = { imageSummaries.Select(Map) } };
    public static ImageReply Map(ImageSummary imageSummary) => new()
    {
        Id = imageSummary.Id,
        Created = imageSummary.Created,
        ParentId = imageSummary.ParentId,
        RepoDigests = { imageSummary.RepoDigests },
        RepoTags = { imageSummary.RepoTags },
        SharedSize = imageSummary.SharedSize,
        Size = imageSummary.Size,
        VirtualSize = imageSummary.VirtualSize ?? 0,
        Labels = { imageSummary.Labels }
    };
}
