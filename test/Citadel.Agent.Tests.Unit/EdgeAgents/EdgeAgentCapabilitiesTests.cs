using System.Text.Json;
using Application.EdgeAgents;

namespace Citadel.Agent.Tests.Unit.EdgeAgents;

public sealed class EdgeAgentCapabilitiesTests
{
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
