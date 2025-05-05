using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Agent.Server.Images;
using FluentValidation;
using Hosting.Common;
using LightResults;
using Mediator;
using Refit;
using SDK.Features.Networks.Queries;
using SDK.Helpers;
using SDK.Mappers;
using static Agent.Server.Images.ConfigMessage.Types;

namespace SDK.Features.Images.Queries;

public sealed record InspectImage (string Id) : IQuery<Result<InspectImageReply>>
{
    internal class Validator : AbstractValidator<InspectImage>
    {
        public Validator()
        {
            RuleFor(s => s.Id).ValidHashId();
        }
    }
}

internal class InspectImageHandler(IDockerClient dockerClient) : IQueryHandler<InspectImage, Result<InspectImageReply>>
{
    public async ValueTask<Result<InspectImageReply>> Handle(InspectImage query, CancellationToken cancellationToken)
    {
        try
        {
            var response = await dockerClient.ImageInspect(query.Id, null, cancellationToken: cancellationToken);
            return response.MapInspect();
        }
        catch (ApiException ex)
        {
            return ex.ToError<InspectImageReply>();
        }
        catch (Exception ex)
        {
            return Result.Failure<InspectImageReply>(ex.Message);
        }
    }
}

internal static partial class MappingExtensions
{
    public static InspectImageReply MapInspect(this ImageInspect image)
    {
        return new InspectImageReply
        {
            Id = image.Id ?? "",
            Descriptor_ = image.Descriptor?.Map() ?? new DescriptorMessage(),
            Manifests = { image.Manifests?.Select(m => m.Map()) ?? [] },
            RepoTags = { image.RepoTags ?? [] },
            RepoDigests = { image.RepoDigests ?? [] },
            Parent = image.Parent ?? "",
            Comment = image.Comment ?? "",
            Created = image.Created ?? "",
            DockerVersion = image.DockerVersion ?? "",
            Author = image.Author ?? "",
            Config = image.Config?.Map() ?? new ConfigMessage(),
            Architecture = image.Architecture ?? "",
            Variant = image.Variant ?? "",
            Os = image.Os ?? "",
            OsVersion = image.OsVersion ?? "",
            Size = image.Size ?? 0,
            VirtualSize = image.VirtualSize ?? 0,
            GraphDriver = image.GraphDriver?.Map() ?? new GraphDriverMessage(),
            RootFS = image.RootFS?.Map() ?? new RootFSMessage(),
            Metadata = image.Metadata?.Map() ?? new MetadataMessage()
        };
    }

    public static ManifestMessage Map(this ImageManifestSummary imageManifest)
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

    public static AttestationDataMessage Map(this AttestationData attestationData)
    {
        return new AttestationDataMessage
        {
            For = attestationData.For ?? "",
        };
    }

    public static DescriptorMessage Map(this OCIDescriptor descriptor)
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

    public static PlatformDescriptorMessage Map (this OCIPlatform platform)
    {
        if (platform == null) return new PlatformDescriptorMessage();
        return new PlatformDescriptorMessage
        {
            Architecture = platform.Architecture ?? "",
            Os = platform.Os ?? "",
            OsVersion = platform.OsVersion?? "",
            Variant = platform.Variant ?? "",
            OsFeatures = { platform.OsFeatures ?? [] },
        };
    }
    public static ConfigMessage Map(this ImageConfig config)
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

    public static HealthcheckMessage Map(this HealthConfig health)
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

    public static GraphDriverMessage Map(this DriverData driver)
    {
        if (driver == null) return new GraphDriverMessage();
        return new GraphDriverMessage
        {
            Name = driver.Name ?? "",
            Data = driver.Data?.Map() ?? new GraphDriverDataMessage()
        };
    }

    public static GraphDriverDataMessage Map(this IDictionary<string, string> data)
    {
        if (data == null) return new GraphDriverDataMessage();
        return new GraphDriverDataMessage
        {
            MergedDir = data.TryGetValue("MergedDir", out var mergedDir) ? mergedDir : "",
            UpperDir = data.TryGetValue("UpperDir", out var upperDir) ? upperDir : "",
            WorkDir = data.TryGetValue("WorkDir", out var workDir) ? workDir : ""
        };
    }

    public static RootFSMessage Map(this RootFS root)
    {
        if (root == null) return new RootFSMessage();
        return new RootFSMessage
        {
            Type = root.Type ?? "",
            Layers = { root.Layers ?? [] }
        };
    }

    public static MetadataMessage Map(this Metadata metadata)
    {
        if (metadata == null) return new MetadataMessage();
        return new MetadataMessage
        {
            LastTagTime = metadata.LastTagTime ?? ""
        };
    }

}