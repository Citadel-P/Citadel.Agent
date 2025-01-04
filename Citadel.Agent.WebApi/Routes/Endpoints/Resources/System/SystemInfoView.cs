namespace WebApi.Routes.Endpoints.Resources.System;

public sealed record SystemInfoView(
    string DaemonId,
    long Created,
    long MemTotal,
    double MemoryUsage,
    double CpuUsage,
    double? RxBytes,
    double? TxBytes,
    short NetworksCount,
    short VolumesCount,
    string AgentVersion,
    long Containers,
    long ContainersRunning,
    long ContainersPaused,
    long ContainersStopped,
    long Images,
    string Driver,
    IList<string[]> DriverStatus,
    string OperatingSystem,
    string OsVersion,
    string OsType,
    string Architecture,
    long Ncpu,
    string ServerVersion,
    SwarmInfoView Swarm
    );