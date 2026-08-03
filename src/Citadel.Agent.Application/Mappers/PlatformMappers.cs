using Citadel.Platforms.V1;
using Citadel.SharedModels.V1;
using Application.Services;
using Hosting.DockerClient.Models.Platforms;
using Google.Protobuf.WellKnownTypes;
using DockerPruneResource = Hosting.DockerClient.Models.Platforms.DockerPruneResource;
using DockerPruneResult = Hosting.DockerClient.Models.Platforms.PlatformPruneResult;
namespace Application.Mappers;

internal static class PlatformMappers
{
    internal static PlatformInfoResponse Map(this PlatformInfoResult response)
    {
        var message = new PlatformInfoResponse
        {
            Id = response.Id,
            AgentVersion = ApplicationVersion.AgentVersion,
            NetworkCount = response.NetworkCount,
            VolumeCount = response.VolumeCount, 
            Created = response.CreatedAt,
            Architecture = response.Architecture,
            OperatingSystem = response.OperatingSystem,
            ServerVersion = response.ServerVersion,
            Driver = response.Driver,
            ImageCount = response.ImageCount,
            OsType = response.OsType,
            OsVersion = response.OsVersion,
            MemTotal = response.MemoryTotal,
            CpuCount = response.CpuCount,
            ApiVersion = response.ApiVersion,
            MinimumApiVersion = response.MinimumApiVersion,
            SwarmInfo = response.SwarmInfo?.Map(),
            AgentRuntimeImage = response.AgentRuntimeImage ?? string.Empty
        };

        if (response.ImageUsedBytes is { } imageUsedBytes)
            message.ImageUsedBytes = imageUsedBytes;
        if (response.VolumeUsedBytes is { } volumeUsedBytes)
            message.VolumeUsedBytes = volumeUsedBytes;

        return message;
    }

    internal static CheckHealthResponse Map(this HealthCheckResult response) 
        => new () { Healthy = response.Healthy };

    internal static SwarmInfoMessage Map(this SwarmInfoResult response)
    {
        var message = new SwarmInfoMessage()
        {
            NodeID = response.NodeId,
            ControlAvailable = response.ControlAvailable,
            Error = response.Error ?? string.Empty,
            NodeAddr = response.NodeAddress,
            LocalNodeState = response.LocalNodeState.ToString(),
            Nodes = response.Nodes,
            Managers = response.Managers,
            ClusterID = response.ClusterId ?? string.Empty,
            RemoteManagers = { response.RemoteManagers?.Select(s => new SwarmPeerMessage() { Addr = s.Address, NodeID = s.NodeId }) ?? [] },
        };

        if (response.ClusterCreatedAt is { } clusterCreatedAt)
            message.ClusterCreatedAt = Timestamp.FromDateTimeOffset(clusterCreatedAt);
        if (response.ServiceCount is { } serviceCount)
            message.ServiceCount = serviceCount;
        if (response.RunningTaskCount is { } runningTaskCount)
            message.RunningTaskCount = runningTaskCount;

        return message;
    }

    internal static PlatformStatMessage Map(this PlatformStatResult response)
    {
        var message = new PlatformStatMessage
        { 
            MemoryUsage = response.MemoryUsage,
            CpuUsage = response.CpuUsage,
            RxBytes = response.RxBytes,
            TxBytes = response.TxBytes,
            ContainerCount = response.ContainerCount,
            ContainersRunning = response.ContainersRunning,
            ContainersPaused = response.ContainersPaused,
            ContainersStopped = response.ContainersStopped
        };

        if (response.DiskUsedBytes is { } diskUsedBytes)
            message.DiskUsedBytes = diskUsedBytes;
        if (response.DiskTotalBytes is { } diskTotalBytes)
            message.DiskTotalBytes = diskTotalBytes;
        if (response.DiskUsage is { } diskUsage)
            message.DiskUsage = diskUsage;

        return message;
    }

    internal static PlatformStatsResponse Map(this PlatformStreamResult platform)
    {
        var response = new PlatformStatsResponse
        {
            CpuCount = platform.CpuCount,
            MemTotal = platform.MemoryTotal,
            ImageCount = platform.ImageCount,
            NetworkCount = platform.NetworkCount,
            VolumeCount = platform.VolumeCount,
            AgentVersion = ApplicationVersion.AgentVersion,
            Stat = platform.PlatformStatistics?.Map() ?? new PlatformStatMessage()
        };

        if (platform.ImageUsedBytes is { } imageUsedBytes)
            response.ImageUsedBytes = imageUsedBytes;
        if (platform.VolumeUsedBytes is { } volumeUsedBytes)
            response.VolumeUsedBytes = volumeUsedBytes;

        return response;
    }

    internal static DockerPruneResource Map(this PruneResource resource)
        => resource switch
        {
            PruneResource.All => DockerPruneResource.All,
            PruneResource.Volume => DockerPruneResource.Volume,
            PruneResource.Network => DockerPruneResource.Network,
            PruneResource.Image => DockerPruneResource.Image,
            PruneResource.Build => DockerPruneResource.Build,
            _ => DockerPruneResource.All
        };

    internal static PruneResource Map(this DockerPruneResource resource)
        => resource switch
        {
            DockerPruneResource.All => PruneResource.All,
            DockerPruneResource.Volume => PruneResource.Volume,
            DockerPruneResource.Network => PruneResource.Network,
            DockerPruneResource.Image => PruneResource.Image,
            DockerPruneResource.Build => PruneResource.Build,
            _ => PruneResource.Unspecified
        };

    internal static PruneResponse Map(this DockerPruneResult response)
    {
        var result = new PruneResponse
        {
            Resource = response.Resource.Map(),
            SpaceReclaimed = response.SpaceReclaimed
        };
        result.VolumesDeleted.AddRange(response.VolumesDeleted);
        result.NetworksDeleted.AddRange(response.NetworksDeleted);
        result.ImagesDeleted.AddRange(response.ImagesDeleted);
        result.BuildCacheDeleted.AddRange(response.BuildCacheDeleted);
        return result;
    }
}
