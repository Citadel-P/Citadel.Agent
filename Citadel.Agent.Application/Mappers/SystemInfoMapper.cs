using Citadel.Agent.Platforms.V1;
using Citadel.Agent.Common.V1;
using Hosting.Common;
using Hosting.DockerClient.Models.Platforms;
namespace Application.Mappers;

internal static class SystemInfoMapper
{
    public static PlatformInfoResponse Map(this PlatformInfoResult response)
    {
        return new PlatformInfoResponse()
        {
            Id = response.Id,
            AgentVersion = Constants.GetAssemblyVersion,
            NetworkCount = response.NetworkCount,
            VolumeCount = response.VolumeCount, 
            Created = response.CreatedAt,
            Architecture = response.Architecture,
            OperatingSystem = response.OperatingSystem,
            ServerVersion = response.ServerVersion,
            Driver = response.Driver,
            ContainerCount = response.ContainerCount,
            ContainersRunning = response.ContainersRunning,
            ContainersPaused = response.ContainersPaused,
            ContainersStopped = response.ContainersStopped,
            ImageCount = response.ImageCount,
            OsType = response.OsType,
            OsVersion = response.OsVersion,
            MemTotal = response.MemoryTotal,
            CpuCount = response.CpuCount,
            SwarmInfo = response.SwarmInfo?.Map(),
        };
    }

    public static CheckHealthResponse Map(this HealthCheckResult response) 
        => new () { Healthy = response.Healthy };

    public static SwarmInfoMessage Map(this SwarmInfoResult response)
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

    public static PlatformStatMessage Map(this PlatformStatResult response)
    {
        return new PlatformStatMessage
        { 
            MemoryUsage = response.MemoryUsage,
            CpuUsage = response.CpuUsage,
            RxBytes = response.RxBytes,
            TxBytes = response.TxBytes
        };
    }

    public static PlatformStatsResponse Map(this PlatformStreamResult platform)
    {
        return new PlatformStatsResponse
        {
            CpuCount = platform.CpuCount,
            MemTotal = platform.MemoryTotal,
            ImageCount = platform.ImageCount,
            NetworkCount = platform.NetworkCount,
            VolumeCount = platform.VolumeCount,
            ContainerCount = platform.ContainerCount,
            ContainersPaused = platform.ContainersPaused,
            ContainersRunning = platform.ContainersRunning,
            ContainersStopped = platform.ContainersStopped,
            Stat = platform.PlatformStatistics?.Map() ?? new PlatformStatMessage()
        };
    }
}