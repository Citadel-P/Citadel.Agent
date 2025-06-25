using System.Text.Json;
using Citadel.Agent.Volumes.V1;
using Hosting.DockerClient;
using Hosting.DockerClient.Serializer;
using LightResults;
using Mediator;

namespace Application.Features.Volumes.Queries;

public sealed record InspectVolume(string Name) : IQuery<Result<VolumeResponse>>;

internal sealed class InspectVolumeHandler(IDockerClient dockerClient) : IQueryHandler<InspectVolume, Result<VolumeResponse>>
{
    public async ValueTask<Result<VolumeResponse>> Handle(InspectVolume query, CancellationToken cancellationToken)
    {
        try
        {
            var response = await dockerClient.VolumeInspect(query.Name, cancellationToken: cancellationToken);
            var inUse = await IsVolumeInUse(query.Name, cancellationToken); //response.UsageData.RefCount > 0;
            return response.MapInspect(inUse);
        }
        catch (Exception ex)
        {
            return Result.Failure<VolumeResponse>(ex.Message);
        }
    }

    private async Task<bool> IsVolumeInUse(string volumeName, CancellationToken cancellationToken)
    {
        var filters = new Dictionary<string, List<string>>()
        {
            ["dangling"] = ["false"],
            ["name"] = [volumeName]
        };
        
        var dangling = await dockerClient.VolumeList(JsonSerializer.Serialize(filters, FilterJsonContext.Default.DictionaryStringListString), cancellationToken: cancellationToken);
        return dangling.Volumes.Count != 0;
    }
}

internal static partial class MappingExtensions
{
    public static VolumeResponse MapInspect(this Volume volume, bool inUse)
    {
        return new VolumeResponse
        {
            InUse = inUse,
            Name = volume.Name,
            Driver = volume.Driver,
            Scope = volume.Scope.ToString(),
            Mountpoint = volume.Mountpoint,
            CreatedAt = volume.CreatedAt,
            Labels = { volume.Labels ?? new Dictionary<string, string>() },
            Options = { volume.Options ?? new Dictionary<string, string>() },
            Status = { volume.Status?.ToDictionary(s => s.Key, s => s.Value.ToString()) ?? [] },
            ClusterVolume = volume.ClusterVolume?.Map(),
            UsageData = volume.UsageData is null ? null : new UsageDataMessage
            {
                RefCount = volume.UsageData?.RefCount ?? -1,
                Size = volume.UsageData?.Size ?? -1,
            },
        };
    }

    internal static ClusterVolumeMessage Map(this ClusterVolume volume)
    {
        return new ClusterVolumeMessage
        {
            Id = volume.ID,
            Version = volume.Version?.Map(),
            CreatedAt = volume.CreatedAt,
            UpdatedAt = volume.UpdatedAt,
            Spec = volume.Spec?.Map(),
            Info = volume.Info?.Map(),
            PublishStatus = { volume.PublishStatus?.Select(Map) ?? [] },
        };
    }

    internal static PublishStatusMessage Map(this PublishStatus status)
    {
        return new PublishStatusMessage()
        {
            NodeID = status.NodeID,
            State = status.State?.ToString(),
            PublishContext = { status.PublishContext ?? new Dictionary<string, string>() },
        };
    }

    internal static ClusterVolumeInfoMessage Map(this Info info)
    {
        return new ClusterVolumeInfoMessage
        {
            CapacityBytes = info.CapacityBytes,
            VolumeID = info.VolumeID,
            VolumeContext = { info.VolumeContext ?? new Dictionary<string, string>() },
            AccessibleTopology = { info.AccessibleTopology?.Select(Map) ?? [] },
        };
    }

    internal static TopologyEntryMessage Map(this Topology topology)
    {
        return new TopologyEntryMessage()
        {
            Labels = { topology.ToDictionary(s => s.Key, s => s.Value.ToString()) }
        };
    }

    internal static VolumeSpecMessage Map(this ClusterVolumeSpec spec)
    {
        return new VolumeSpecMessage
        {
            Group = spec.Group,
            AccessMode = spec.AccessMode?.Map(),
        };
    }

    internal static VolumeAccessModeMessage Map(this AccessMode accessMode)
    {
        return new VolumeAccessModeMessage
        {
            Scope = accessMode.Scope == AccessModeScope.Multi ? VolumeScopeType.Multi : VolumeScopeType.Single,
            Sharing = accessMode.Sharing?.Map() ?? VolumeSharingType.None,
            Availability = accessMode.Availability?.ToString(),
            Secrets = { accessMode.Secrets?.Select(Map) ?? [] },
            CapacityRange = accessMode.CapacityRange?.Map()
        };
    }

    internal static VolumeCapacityRange Map(this CapacityRange range)
    {
        return new VolumeCapacityRange
        {
            LimitBytes = range.LimitBytes,
            RequiredBytes = range.RequiredBytes,
        };
    }

    internal static VolumeSecretMessage Map(this Secrets2 secret)
    {
        return new VolumeSecretMessage
        {
            Key = secret.Key,
            Secret = secret.Secret,
        };
    }

    internal static VolumeSharingType Map(this AccessModeSharing sharing)
    {
        return sharing switch
        {
            AccessModeSharing.All => VolumeSharingType.All,
            AccessModeSharing.Readonly => VolumeSharingType.Readonly,
             AccessModeSharing.Onewriter => VolumeSharingType.Onewriter,
            _ => VolumeSharingType.None
        };
    } 

    internal static VolumVersionMessage Map(this ObjectVersion version)
    {
        return new VolumVersionMessage
        {
             Index = version.Index is not null ? (long)version.Index : 0,
        };
    }
}