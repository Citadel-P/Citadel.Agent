using Riok.Mapperly.Abstractions;
using SystemInfoView = WebApi.Routes.Endpoints.Resources.System.SystemInfoView;
using SwarmInfoView = WebApi.Routes.Endpoints.Resources.System.SwarmInfoView;
using SwarmPeerView = WebApi.Routes.Endpoints.Resources.System.SwarmPeerView;
using Citadel.Server.Gplatform;

namespace WebApi.Controllers.V1.Resources;

[Mapper]
public static partial class Mapper
{
    //[MapProperty(nameof(SystemInfoRequest.Id), nameof(SystemInfoView.DaemonId))]
    //public static partial SystemInfoView Map(SystemInfoRequest systemInfo);

    public static SystemInfoView Map(SystemInfoMessage systemInfo) 
        => new (
            DaemonId: systemInfo.Id,
            Created: systemInfo.Created,
            MemTotal: systemInfo.MemTotal,
            MemoryUsage: systemInfo.MemoryUsage,
            CpuUsage: systemInfo.CpuUsage,
            RxBytes: systemInfo.RxBytes,
            TxBytes: systemInfo.TxBytes,
            NetworksCount: (short)systemInfo.NetworksCount,
            VolumesCount: (short)systemInfo.VolumesCount,
            AgentVersion: systemInfo.AgentVersion,
            Containers: systemInfo.Containers,
            ContainersRunning: systemInfo.ContainersRunning,
            ContainersPaused: systemInfo.ContainersPaused,
            ContainersStopped: systemInfo.ContainersStopped,
            Images: systemInfo.Images,
            Driver: systemInfo.Driver,
            DriverStatus: null,
            OperatingSystem: systemInfo.OperatingSystem,
            OsVersion: systemInfo.OsVersion,
            OsType: systemInfo.OsType,
            Architecture: systemInfo.Architecture,
            Ncpu: systemInfo.Ncpu,
            ServerVersion: systemInfo.ServerVersion,
            Swarm: systemInfo.SwarmInfo.Map()
        );

    public static SwarmInfoView Map(this SwarmInfoMessage swarmInfo)
        => new (
            NodeID: swarmInfo?.NodeID,
            NodeAddr: swarmInfo?.NodeAddr,
            LocalNodeState: swarmInfo?.LocalNodeState,
            ControlAvailable: swarmInfo?.ControlAvailable ?? false,
            Error: swarmInfo?.Error,
            Nodes: swarmInfo?.Nodes ?? 0,
            Managers: swarmInfo?.Managers ?? 0,
            RemoteManagers: [.. swarmInfo?.RemoteManagers?.Map() ?? []]);
            

    public static IEnumerable<SwarmPeerView> Map(this IEnumerable<SwarmPeerMessage> swarmPeers) 
        => swarmPeers.Select(Map);

    public static SwarmPeerView Map(this SwarmPeerMessage swarmPeer) 
        => new (
            NodeID: swarmPeer.NodeID,
            Addr: swarmPeer.Addr);
}
