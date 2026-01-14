using Citadel.SharedModels.V1;
using Citadel.Volumes.V1;
using Hosting.DockerClient;
using Hosting.DockerClient.Models.Volumes;

namespace Application.Mappers;

internal static class VolumeMappers
{
    internal static ListVolumesResponse Map(this ListVolumesResult result)
    {
        return new ListVolumesResponse() { Volumes = { result.Volumes.Map() } };
    }

    private static IEnumerable<VolumeResponse> Map(this IEnumerable<VolumeResult> volumes)
    {
        return volumes.Select(volume => volume.Map());
    }

    internal static VolumeResponse Map(this VolumeResult volume)
    {
        return new VolumeResponse
        {
            Name = volume.Name,
            Driver = volume.Driver,
            Mountpoint = volume.Mountpoint,
            Scope = volume.Scope.ToString(),
            CreatedAt = volume.CreatedAt,
            InUse = volume.InUse,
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

    private static ClusterVolumeMessage Map(this ClusterVolume volume)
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

    private static PublishStatusMessage Map(this PublishStatus status)
    {
        return new PublishStatusMessage()
        {
            NodeID = status.NodeID,
            State = status.State?.ToString(),
            PublishContext = { status.PublishContext ?? new Dictionary<string, string>() },
        };
    }

    private static ClusterVolumeInfoMessage Map(this Info info)
    {
        return new ClusterVolumeInfoMessage
        {
            CapacityBytes = info.CapacityBytes,
            VolumeID = info.VolumeID,
            VolumeContext = { info.VolumeContext ?? new Dictionary<string, string>() },
            AccessibleTopology = { info.AccessibleTopology?.Select(Map) ?? [] },
        };
    }

    private static TopologyEntryMessage Map(this Topology topology)
    {
        return new TopologyEntryMessage()
        {
            Labels = { topology.ToDictionary(s => s.Key, s => s.Value.ToString()) }
        };
    }

    private static VolumeSpecMessage Map(this ClusterVolumeSpec spec)
    {
        return new VolumeSpecMessage
        {
            Group = spec.Group,
            AccessMode = spec.AccessMode?.Map(),
        };
    }

    private static VolumeAccessModeMessage Map(this AccessMode accessMode)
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

    private static VolumeCapacityRange Map(this CapacityRange range)
    {
        return new VolumeCapacityRange
        {
            LimitBytes = range.LimitBytes,
            RequiredBytes = range.RequiredBytes,
        };
    }

    private static VolumeSecretMessage Map(this Secrets2 secret)
    {
        return new VolumeSecretMessage
        {
            Key = secret.Key,
            Secret = secret.Secret,
        };
    }

    private static VolumeSharingType Map(this AccessModeSharing sharing)
    {
        return sharing switch
        {
            AccessModeSharing.All => VolumeSharingType.All,
            AccessModeSharing.Readonly => VolumeSharingType.Readonly,
            AccessModeSharing.Onewriter => VolumeSharingType.Onewriter,
            _ => VolumeSharingType.None
        };
    }

    private static VolumVersionMessage Map(this ObjectVersion version)
    {
        return new VolumVersionMessage
        {
            Index = version.Index is not null ? (long)version.Index : 0,
        };
    }

    internal static RemoveVolumeResponse Map(this DeleteVolumeResult _) => new ();
}
