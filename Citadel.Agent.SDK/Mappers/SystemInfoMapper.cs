using Citadel.Common;
using SDK.Helpers;

namespace SDK.Mappers;

internal static class SystemInfoMapper
{
    public static PlatformInfoMessage Map(this SystemInfo response)
    {
        return new PlatformInfoMessage()
        {
            Id = response.ID,
            AgentVersion = Constants.GetAssemblyVersion,
            MemoryUsage = 0 ,// Placeholder, will be set later
            CpuUsage = 0, // Placeholder, will be set later
            RxBytes = 0, // Placeholder, will be set later
            TxBytes = 0, // Placeholder, will be set later
            NetworksCount = 0, // Placeholder, will be set later
            VolumesCount = 0, // Placeholder, will be set later
            Created = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            Architecture = response.Architecture,
            OperatingSystem = response.OperatingSystem,
            ServerVersion = response.ServerVersion,
            Driver = response.Driver,
            Containers = response.Containers ?? 0,
            ContainersRunning = response.ContainersRunning ?? 0,
            ContainersPaused = response.ContainersPaused ?? 0,
            ContainersStopped = response.ContainersStopped ?? 0,
            Images = response.Images ?? 0,
            OsType = response.OSType,
            OsVersion = response.OSVersion,
            MemTotal = response.MemTotal ?? 0,
            Ncpu = response.NCPU ?? 0,
            SwarmInfo = response.Swarm?.Map(),
        };
    }

    public static SwarmInfoMessage Map(this SwarmInfo response)
    {
        return new SwarmInfoMessage()
        {
            NodeID = response.NodeID,
            ControlAvailable = response.ControlAvailable ?? false,
            Error = response.Error,
            NodeAddr = response.NodeAddr,
            LocalNodeState = response.LocalNodeState.ToString(),
            Nodes = response.Nodes ?? 0,
            Managers = response.Managers ?? 0,
            RemoteManagers = { response.RemoteManagers?.Select(s => new SwarmPeerMessage() { Addr = s.Addr, NodeID = s.NodeID }) ?? [] },
        };
    }
}