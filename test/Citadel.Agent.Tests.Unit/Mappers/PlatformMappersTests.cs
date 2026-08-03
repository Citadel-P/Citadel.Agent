using Application.Mappers;
using Application.Services;
using Hosting.DockerClient.Models.Platforms;

namespace Tests.Unit.Mappers;

public sealed class PlatformMappersTests
{
    [Fact]
    public void MapPlatformInfo_ShouldReportAgentReleaseVersion()
    {
        var source = new PlatformInfoResult(
            Id: "platform",
            CreatedAt: 0,
            NetworkCount: 1,
            VolumeCount: 2,
            AgentVersion: "1.0",
            ImageCount: 3,
            Driver: "overlay2",
            OperatingSystem: "linux",
            OsVersion: "1",
            OsType: "linux",
            Architecture: "amd64",
            CpuCount: 4,
            MemoryTotal: 5,
            ServerVersion: "28.0.0",
            ApiVersion: "1.49",
            MinimumApiVersion: "1.41",
            SwarmInfo: null,
            ImageUsedBytes: 2048,
            VolumeUsedBytes: 4096);

        var response = source.Map();

        Assert.Equal(ApplicationVersion.AgentVersion, response.AgentVersion);
        Assert.Equal("1.49", response.ApiVersion);
        Assert.Equal("1.41", response.MinimumApiVersion);
        Assert.True(response.HasImageUsedBytes);
        Assert.Equal(2048, response.ImageUsedBytes);
        Assert.True(response.HasVolumeUsedBytes);
        Assert.Equal(4096, response.VolumeUsedBytes);
    }

    [Fact]
    public void MapPlatformInfo_ShouldReportSwarmIdentity()
    {
        var clusterCreatedAt = new DateTimeOffset(2026, 8, 3, 12, 0, 0, TimeSpan.Zero);
        var source = new PlatformInfoResult(
            Id: "daemon",
            CreatedAt: 0,
            NetworkCount: 1,
            VolumeCount: 2,
            AgentVersion: "1.0",
            ImageCount: 3,
            Driver: "overlay2",
            OperatingSystem: "linux",
            OsVersion: "1",
            OsType: "linux",
            Architecture: "amd64",
            CpuCount: 4,
            MemoryTotal: 5,
            ServerVersion: "28.0.0",
            ApiVersion: "1.49",
            MinimumApiVersion: "1.41",
            SwarmInfo: new SwarmInfoResult(
                NodeId: "node",
                NodeAddress: "10.0.0.1",
                LocalNodeState: "Active",
                ControlAvailable: true,
                Error: null,
                RemoteManagers: [new SwarmPeerResult("manager", "10.0.0.2")],
                Nodes: 2,
                Managers: 1,
                ClusterId: "cluster",
                ClusterCreatedAt: clusterCreatedAt,
                ServiceCount: 4,
                RunningTaskCount: 7));

        var response = source.Map();

        Assert.Equal("cluster", response.SwarmInfo.ClusterID);
        Assert.Equal(clusterCreatedAt, response.SwarmInfo.ClusterCreatedAt.ToDateTimeOffset());
        Assert.Equal(4, response.SwarmInfo.ServiceCount);
        Assert.Equal(7, response.SwarmInfo.RunningTaskCount);
        var manager = Assert.Single(response.SwarmInfo.RemoteManagers);
        Assert.Equal("manager", manager.NodeID);
        Assert.Equal("10.0.0.2", manager.Addr);
    }

    [Fact]
    public void MapPlatformStats_ShouldReportAgentReleaseVersion()
    {
        var source = new PlatformStreamResult(
            NetworkCount: 1,
            VolumeCount: 2,
            ImageCount: 3,
            CpuCount: 4,
            MemoryTotal: 5,
            AgentVersion: "1.0",
            PlatformStatistics: new PlatformStatResult(
                MemoryUsage: 1,
                CpuUsage: 2,
                RxBytes: 3,
                TxBytes: 4,
                ContainerCount: 5,
                ContainersRunning: 4,
                ContainersPaused: 0,
                ContainersStopped: 1,
                DiskUsedBytes: 6,
                DiskTotalBytes: 10,
                DiskUsage: 60),
            ImageUsedBytes: 2048,
            VolumeUsedBytes: 4096);

        var response = source.Map();

        Assert.Equal(ApplicationVersion.AgentVersion, response.AgentVersion);
        Assert.True(response.HasImageUsedBytes);
        Assert.Equal(2048, response.ImageUsedBytes);
        Assert.True(response.HasVolumeUsedBytes);
        Assert.Equal(4096, response.VolumeUsedBytes);
        Assert.True(response.Stat.HasDiskUsedBytes);
        Assert.Equal(6, response.Stat.DiskUsedBytes);
    }
}
