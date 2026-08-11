using Citadel.Images.V1;
using Citadel.SharedModels.V1;
using Google.Protobuf.Collections;
using Hosting.DockerClient;
using Hosting.DockerClient.HttpClient;
using Hosting.DockerClient.Models.Images;
using static Citadel.Images.V1.ConfigMessage.Types;

namespace Application.Mappers;

internal static class ImageMappers
{
    internal static ListImageResponse Map(IEnumerable<ImageSummary> imageSummaries) => new() { Images = { imageSummaries.Select(Map) } };
    internal static ImageReply Map(ImageSummary imageSummary) => new()
    {
        Id = imageSummary.Id,
        Created = imageSummary.Created,
        ParentId = imageSummary.ParentId ?? "",
        RepoDigests = { imageSummary.RepoDigests ?? [] },
        RepoTags = { imageSummary.RepoTags ?? [] },
        SharedSize = imageSummary.SharedSize,
        Size = imageSummary.Size,
        VirtualSize = imageSummary.VirtualSize ?? 0,
        Containers = imageSummary.Containers,
        Labels = { imageSummary.Labels ?? new Dictionary<string, string>() }
    };

    internal static DeleteImageResponse Map(this DeleteImageResult result)
    {
        return new DeleteImageResponse
        {
            Items = 
            { 
                result.Items.Select(s => new DeleteImageResponseItem
                {
                     Result = 
                     { 
                         new Dictionary<string, string>
                         {
                             ["Deleted"] = s.Result.TryGetValue("Deleted", out var deleted) ? deleted : string.Empty,
                             ["Untagged"] = s.Result.TryGetValue("Untagged", out var untagged) ? untagged : string.Empty
                         }
                     }
                }).ToList() 
            }

        };
    }

    internal static PullImageResponse Map(this JSONMessage message)
    {
        return new PullImageResponse()
        {
            Id = message.ID,
            From = message.From,
            Progress = message.Progress?.Map(),
            Error = message.Error?.Map(),
            ErrorMessage = message.ErrorMessage,
            Stream = message.Stream,
            Status = message.Status,
            ProgressMessage = message.ProgressMessage,
        };
    }

    internal static ImageBuildResponse MapBuild(this JSONMessage message)
    {
        return new ImageBuildResponse
        {
            Id = message.ID,
            Progress = message.Progress?.Map(),
            Error = message.Error?.Map(),
            ErrorMessage = message.ErrorMessage,
            Stream = message.Stream,
            Status = message.Status,
            ProgressMessage = message.ProgressMessage,
        };
    }

    internal static CheckBuildHostResponse Map(this BuildHostCheckResult result)
        => new()
        {
            Available = result.Available,
            DockerVersion = result.DockerVersion ?? string.Empty,
            ApiVersion = result.ApiVersion ?? string.Empty,
            OperatingSystem = result.OperatingSystem ?? string.Empty,
            Architecture = result.Architecture ?? string.Empty,
            BuildKitVersion = result.BuildKitVersion ?? string.Empty
        };

    internal static JSONProgressReply Map(this JSONProgress progress)
    {
        return new JSONProgressReply()
        {
            Current = progress.Current,
            Start = progress.Start,
            Total = progress.Total,
            Units = progress.Units,
        };
    }

    internal static JSONErrorReply Map(this JSONError message)
    {
        return new JSONErrorReply()
        {
            Code = message.Code,
            Message = message.Message,
        };
    }

    internal static InspectImageResponse Map(this ImageInspectResult image)
    {
        return new InspectImageResponse
        {
            Id = image.Id ?? "",
            Cmd = { image.Cmd },
            Os = image.Os ?? "",
            Architecture = image.Architecture ?? "",
            Env = { image.Env ?? [] },
            RepoTags = { image.RepoTags ?? [] },
            Volumes = { image.Volumes ?? [] },
            Labels = { image.Labels ?? new Dictionary<string, string>() },
            ExposedPorts = { image.ExposedPorts ?? [] },
            Size = image.Size,
            Created = image.Created ?? "",
            Containers = { image.Containers?.Map() },
            Layers = { image.Layers?.Map() ?? [] },
            User = image.User ?? "",
            WorkingDir = image.WorkingDir ?? "",
            EntryPoint = { image.EntryPoint ?? [] },
            StopSignal = image.StopSignal ?? "",
        };
    }

    private static RepeatedField<ContainerImageResult> Map(this IEnumerable<ContainerImage> containers)
        => [..containers.Select(Map)];

    private static ContainerImageResult Map(this ContainerImage container)
        => new ()
        {
            Id = container.Id ?? "",
            Name = container.Name ?? "",
            State = container.State.Map(),
            Volumes = { container.Volumes ?? [] },
            Networks = { container.Networks ?? [] },
            Ports = { container .Ports.Map() }
        };

    internal static RepeatedField<HistoryImageResult> Map(this ICollection<HistoryResponseItem> layers)
    {
        var result = new RepeatedField<HistoryImageResult>();
        foreach (var layer in layers)
        {
            result.Add(new HistoryImageResult
            {
                Id = layer.Id ?? "",
                Created = layer.Created,
                CreatedBy = layer.CreatedBy ?? "",
                Size = layer.Size,
                Comment = layer.Comment ?? ""
            });
        }
        return result;
    }

    internal static ManifestMessage Map(this ImageManifestSummary imageManifest)
    {
        return new ManifestMessage()
        {
            Id = imageManifest.ID ?? "",
            Available = imageManifest.Available,
            Kind = imageManifest.Kind.ToString(),
            Descriptor_ = imageManifest.Descriptor?.Map() ?? new DescriptorMessage(),
            AttestationData = imageManifest.AttestationData?.Map() ?? new AttestationDataMessage(),
            //ImageData = imageManifest.ImageData?.Map() ?? new ImageDataMessage(),
        };
    }

    internal static AttestationDataMessage Map(this AttestationData attestationData)
    {
        return new AttestationDataMessage
        {
            For = attestationData.For ?? "",
        };
    }

    internal static DescriptorMessage Map(this OCIDescriptor descriptor)
    {
        if (descriptor == null) return new DescriptorMessage();
        return new DescriptorMessage
        {
            MediaType = descriptor.MediaType ?? "",
            Digest = descriptor.Digest ?? "",
            Size = descriptor.Size ?? 0,
            Urls = { descriptor.Urls?.Select(s => s.ToString()) ?? [] },
            Annotations = { descriptor.Annotations ?? new Dictionary<string, string>() },
            Data = descriptor.Data,
            Platform = descriptor.Platform?.Map(),
            ArtifactType = descriptor.ArtifactType ?? ""
        };
    }

    internal static PlatformDescriptorMessage Map(this OCIPlatform platform)
    {
        if (platform == null) return new PlatformDescriptorMessage();
        return new PlatformDescriptorMessage
        {
            Architecture = platform.Architecture ?? "",
            Os = platform.Os ?? "",
            OsVersion = platform.OsVersion ?? "",
            Variant = platform.Variant ?? "",
            OsFeatures = { platform.OsFeatures ?? [] },
        };
    }
    internal static ConfigMessage Map(this ImageConfig config)
    {
        if (config == null) return new ConfigMessage();
        return new ConfigMessage
        {
            Hostname = config.Hostname ?? "",
            Domainname = config.Domainname ?? "",
            User = config.User ?? "",
            AttachStdin = config.AttachStdin ?? false,
            AttachStdout = config.AttachStdout ?? false,
            AttachStderr = config.AttachStderr ?? false,
            ExposedPorts = { config.ExposedPorts?.ToDictionary(s => s.Key, s => new Empty()) ?? [] },
            Tty = config.Tty ?? false,
            OpenStdin = config.OpenStdin ?? false,
            StdinOnce = config.StdinOnce ?? false,
            Env = { config.Env ?? [] },
            Cmd = { config.Cmd ?? [] },
            Healthcheck = config.Healthcheck?.Map(),
            ArgsEscaped = config.ArgsEscaped ?? false,
            Image = config.Image ?? "",
            Volumes = { config.Volumes?.ToDictionary(s => s.Key, s => new Empty()) ?? [] },
            WorkingDir = config.WorkingDir ?? "",
            Entrypoint = { config.Entrypoint ?? [] },
            OnBuild = { config.OnBuild ?? [] },
            Labels = { config.Labels ?? new Dictionary<string, string>() },
            StopSignal = config.StopSignal ?? "",
            Shell = { config.Shell ?? [] }
        };
    }

    internal static HealthcheckMessage Map(this HealthConfig health)
    {
        return new HealthcheckMessage()
        {
            Test = { health.Test ?? [] },
            Interval = health.Interval ?? 0,
            Timeout = health.Timeout ?? 0,
            Retries = health.Retries ?? 0,
            StartPeriod = health.StartPeriod ?? 0,
            StartInterval = health.StartInterval ?? 0
        };
    }

    internal static GraphDriverMessage MapDriver(this DriverData driver)
    {
        if (driver == null) return new GraphDriverMessage();
        return new GraphDriverMessage
        {
            Name = driver.Name ?? "",
            Data = driver.Data?.Map() ?? new GraphDriverDataMessage()
        };
    }

    internal static GraphDriverDataMessage Map(this IDictionary<string, string> data)
    {
        if (data == null) return new GraphDriverDataMessage();
        return new GraphDriverDataMessage
        {
            MergedDir = data.TryGetValue("MergedDir", out var mergedDir) ? mergedDir : "",
            UpperDir = data.TryGetValue("UpperDir", out var upperDir) ? upperDir : "",
            WorkDir = data.TryGetValue("WorkDir", out var workDir) ? workDir : ""
        };
    }

    internal static RootFSMessage Map(this RootFS root)
    {
        if (root == null) return new RootFSMessage();
        return new RootFSMessage
        {
            Type = root.Type ?? "",
            Layers = { root.Layers ?? [] }
        };
    }

    internal static MetadataMessage Map(this Metadata metadata)
    {
        if (metadata == null) return new MetadataMessage();
        return new MetadataMessage
        {
            LastTagTime = metadata.LastTagTime ?? ""
        };
    }

    internal static GetExposedPortsResponse Map (this ExposedPortsResult runImageInfo)
    {
        return new GetExposedPortsResponse()
        {
            Ports = { runImageInfo.Ports ?? [] }
        };
    }

    internal static HistoryImageResponse Map(this IEnumerable<HistoryResponseItem> history)
    {
        return new HistoryImageResponse() { Items = { history.Select(Map) } };
    }

    internal static HistoryImageItemResponse Map(this HistoryResponseItem item)
    {
        return new HistoryImageItemResponse
        {
            Id = item.Id ?? "",
            Created = item.Created,
            CreatedBy = item.CreatedBy ?? "",
            Size = item.Size,
            Comment = item.Comment ?? "",
        };
    }

    internal static ImageReply Map(this ImageResult image)
    {
        return new ImageReply()
        {
            Id = image.Id,
            Created = image.Created,
            ParentId = image.ParentId ?? string.Empty,
            RepoDigests = { image.RepoDigests ?? [] },
            RepoTags = { image.RepoTags ?? [] },
            SharedSize = image.SharedSize,
            Size = image.Size,
            VirtualSize = image.VirtualSize,
            Containers = image.Containers,
            Labels = { image.Labels?.ToDictionary() ?? [] }
        };
    }

    internal static DistributionInspectResponse Map(this DistributionInspect result)
    {
        var descriptor = new OCIDescriptorResponse()
        {
            MediaType = result.Descriptor.MediaType ?? "",
            Digest = result.Descriptor.Digest ?? "",
            Size = result.Descriptor.Size ?? 0,
            ArtifactType = result.Descriptor.ArtifactType ?? "",
            Platform = new OCIPlatformResponse()
            {
                Architecture = result.Descriptor.Platform?.Architecture ?? "",
                Os = result.Descriptor.Platform?.Os ?? "",
                OsVersion = result.Descriptor.Platform?.OsVersion ?? ""
            },
        };

        var response = new DistributionInspectResponse { Descriptor_ = descriptor };
        response.Platforms.AddRange(result.Platforms.Select(static platform => new OCIPlatformResponse
        {
            Architecture = platform.Architecture,
            Os = platform.Os,
            OsVersion = platform.OsVersion
        }));
        return response;
    }
}
