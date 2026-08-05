using Application.Mappers;
using Hosting.DockerClient.Models.Swarm;

namespace Tests.Unit.Mappers;

public sealed class SwarmMapperTests
{
    [Fact]
    public void TaskMapper_ShouldPreserveTheRuntimeContainerId()
    {
        var task = new SwarmTaskResult(
            "task-1",
            1,
            "web.1",
            "service-1",
            1,
            "node-1",
            "Running",
            "Running",
            null,
            null,
            "nginx:latest",
            [],
            null,
            null,
            null,
            "container-1");

        var message = task.Map();

        Assert.Equal("container-1", message.ContainerId);
    }
}
