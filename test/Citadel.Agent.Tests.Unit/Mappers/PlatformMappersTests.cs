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
            SwarmInfo: null,
            ImageUsedBytes: 2048,
            VolumeUsedBytes: 4096);

        var response = source.Map();

        Assert.Equal(ApplicationVersion.AgentVersion, response.AgentVersion);
        Assert.True(response.HasImageUsedBytes);
        Assert.Equal(2048, response.ImageUsedBytes);
        Assert.True(response.HasVolumeUsedBytes);
        Assert.Equal(4096, response.VolumeUsedBytes);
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
