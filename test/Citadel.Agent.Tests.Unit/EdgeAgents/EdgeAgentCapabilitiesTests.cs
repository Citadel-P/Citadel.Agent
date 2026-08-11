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
        Assert.DoesNotContain("images.list", commands);
        Assert.DoesNotContain("volumes.list", commands);
        Assert.DoesNotContain("networks.list", commands);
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
