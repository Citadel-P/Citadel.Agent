using Citadel.Agent.Common.V1;
using Hosting.DockerClient;
using Hosting.DockerClient.Models;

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
}