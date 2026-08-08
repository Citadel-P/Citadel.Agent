using Application.Mappers;
using Hosting.DockerClient;
using Hosting.DockerClient.Models.Containers;

namespace Tests.Unit.Mappers;

public sealed class ContainerMappersTests
{
    [Fact]
    public void MapContainerSummary_ShouldCopySystemLabelsToTransport()
    {
        var source = new ContainerSummary
        {
            Id = "container-id",
            Names = ["/citadel-server"],
            Image = "citadel:latest",
            ImageID = "sha256:citadel",
            Status = "Up",
            Ports = [],
            Labels = new Dictionary<string, string>
            {
                ["com.citadel.system"] = "TRUE",
                ["com.citadel.system-role"] = "core"
            }
        };

        var result = source.Map();

        Assert.True(result.IsSystem);
        Assert.Equal("core", result.SystemRole);
    }

    [Fact]
    public void MapContainerResult_ShouldPreserveUnknownSystemRole()
    {
        var source = new ContainerResult(
            Id: "container-id",
            Name: "/future-system-service",
            IsSystem: true,
            SystemRole: "future-role");

        var result = source.Map();

        Assert.True(result.IsSystem);
        Assert.Equal("future-role", result.SystemRole);
    }

    [Fact]
    public void MapContainerSummary_ShouldCopySwarmTaskClassificationToTransport()
    {
        var source = new ContainerSummary
        {
            Id = "container-id",
            Names = ["/service.1.task"],
            Ports = [],
            Image = "image-1",
            ImageID = "random-sha1",
            Status = "running",
            Labels = new Dictionary<string, string>
            {
                ["com.docker.swarm.task.id"] = "task-id"
            }
        };

        var result = source.Map();

        Assert.True(result.IsSwarmTask);
    }
}
