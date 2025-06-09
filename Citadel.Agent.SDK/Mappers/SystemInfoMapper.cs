using Citadel.Agent.Common.V1;
using SDK.Helpers;

namespace SDK.Mappers;

internal static class SystemInfoMapper
{
    public static PlatformInfoResponse Map(this SystemInfo response)
    {
        return new PlatformInfoResponse()
        {
            Id = response.ID,
            AgentVersion = Constants.GetAssemblyVersion,
            NetworkCount = 0, // Placeholder, will be set later
            VolumeCount = 0, // Placeholder, will be set later
            Created = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            Architecture = response.Architecture,
            OperatingSystem = response.OperatingSystem,
            ServerVersion = response.ServerVersion,
            Driver = response.Driver,
            ContainerCount = response.Containers ?? 0,
            ContainersRunning = response.ContainersRunning ?? 0,
            ContainersPaused = response.ContainersPaused ?? 0,
            ContainersStopped = response.ContainersStopped ?? 0,
            ImageCount = response.Images ?? 0,
            OsType = response.OSType,
            OsVersion = response.OSVersion,
            MemTotal = response.MemTotal ?? 0,
            CpuCount = response.NCPU ?? 0,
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