using Citadel.Platforms.V1;
using Citadel.SharedModels.V1;
using Hosting.DockerClient.Models.Platforms;
namespace Application.Mappers;

internal static class PlatformMappers
{
    internal static PlatformInfoResponse Map(this PlatformInfoResult response)
    {
        return new PlatformInfoResponse()
        {
            Id = response.Id,
            AgentVersion = response.AgentVersion,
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
            SwarmInfo = response.SwarmInfo?.Map(),
        };
    }

    internal static CheckHealthResponse Map(this HealthCheckResult response) 
        => new () { Healthy = response.Healthy };

    internal static SwarmInfoMessage Map(this SwarmInfoResult response)
    {
        return new SwarmInfoMessage()
        {
            NodeID = response.NodeId,
            ControlAvailable = response.ControlAvailable,
            Error = response.Error,
            NodeAddr = response.NodeAddress,
            LocalNodeState = response.LocalNodeState.ToString(),
            Nodes = response.Nodes,
            Managers = response.Managers,
            RemoteManagers = { response.RemoteManagers?.Select(s => new SwarmPeerMessage() { Addr = s.Address, NodeID = s.NodeId }) ?? [] },
        };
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

        return message;
    }

    internal static PlatformStatsResponse Map(this PlatformStreamResult platform)
    {
        return new PlatformStatsResponse
        {
            CpuCount = platform.CpuCount,
            MemTotal = platform.MemoryTotal,
            ImageCount = platform.ImageCount,
            NetworkCount = platform.NetworkCount,
            VolumeCount = platform.VolumeCount,
            AgentVersion = platform.AgentVersion,
            Stat = platform.PlatformStatistics?.Map() ?? new PlatformStatMessage()
        };
    }
}