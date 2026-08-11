using System.Text.Json;
using Application.EdgeAgents;

namespace Citadel.Agent.Tests.Unit.EdgeAgents;

public sealed class EdgeAgentCapabilitiesTests
{
    [Fact]
    public void SwarmNodeAdvertisedCommands_ShouldContainOnlyDeliveredNodeRuntimeOperations()
    {
        using var document = JsonDocument.Parse(EdgeAgentHostedService.SwarmNodeCapabilitiesJson);
        var commands = document.RootElement
            .GetProperty("commands")
            .EnumerateArray()
            .Select(static value => value.GetString())
            .ToHashSet(StringComparer.Ordinal);

        Assert.Contains("containers.list", commands);
        Assert.Contains("containers.inspect", commands);
        Assert.Contains("containers.stats", commands);
        Assert.Contains("containers.exec", commands);
        Assert.DoesNotContain("containers.create", commands);
        Assert.DoesNotContain("containers.execBinary", commands);
        Assert.Contains("containers.createHelper", commands);
        Assert.Contains("containers.execBinaryHelper", commands);
        Assert.Contains("images.list", commands);
        Assert.Contains("images.inspect", commands);
        Assert.Contains("volumes.list", commands);
        Assert.Contains("volumes.inspect", commands);
        Assert.Contains("networks.list", commands);
        Assert.Contains("networks.inspect", commands);
        Assert.DoesNotContain(commands, static command => command?.StartsWith("swarm.", StringComparison.Ordinal) == true);
    }

    [Fact]
    public void AdvertisedCommands_ShouldIncludeEverySwarmOperation()
    {
        using var document = JsonDocument.Parse(EdgeAgentHostedService.CapabilitiesJson);
        var commands = document.RootElement
            .GetProperty("commands")
            .EnumerateArray()
            .Select(static value => value.GetString())
            .ToHashSet(StringComparer.Ordinal);

        string[] expected =
        [
            "swarm.nodes.list", "swarm.nodes.inspect",
            "swarm.services.list", "swarm.services.inspect", "swarm.services.logs",
            "swarm.tasks.list", "swarm.tasks.inspect", "swarm.tasks.logs",
            "swarm.networks.list", "swarm.networks.inspect",
            "swarm.secrets.list", "swarm.secrets.inspect",
            "swarm.configs.list", "swarm.configs.inspect"
        ];

        Assert.All(expected, command => Assert.Contains(command, commands));
    }
}
