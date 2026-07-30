using Agent.WebApi.Transport;
using Application.EdgeAgents;

namespace Tests.Unit.Configuration;

[Collection(EnvironmentVariableCollection.Name)]
public sealed class EnvironmentTemplateTests : IDisposable
{
    private static readonly string[] Variables =
    [
        "ASPNETCORE_ENVIRONMENT",
        "HUB_PUBLIC_KEY",
        "CITADEL_AGENT_MODE",
        "CITADEL_AGENT_PORT",
        "CITADEL_AGENT_TLS_MODE",
        "CITADEL_AGENT_TLS_CERTIFICATE_PATH",
        "CITADEL_AGENT_TLS_PRIVATE_KEY_PATH",
        "CITADEL_EDGE_AGENT_PROFILE",
        "CITADEL_CORE_URL",
        "CITADEL_EDGE_CORE_CA_CERTIFICATE_PATH",
        "CITADEL_EDGE_ENROLLMENT_TOKEN",
        "CITADEL_EDGE_AGENT_KEY_PATH",
        "CITADEL_EDGE_IDENTITY_PATH"
    ];

    private readonly Dictionary<string, string?> originalEnvironment =
        Variables.ToDictionary(
            variable => variable,
            Environment.GetEnvironmentVariable);

    public EnvironmentTemplateTests()
    {
        foreach (var variable in Variables)
        {
            Environment.SetEnvironmentVariable(variable, null);
        }
    }

    public void Dispose()
    {
        foreach (var (variable, value) in originalEnvironment)
        {
            Environment.SetEnvironmentVariable(variable, value);
        }
    }

    [Theory]
    [InlineData(".env.agent.example")]
    [InlineData(".env.build-agent.example")]
    public void RegularAgentTemplate_ShouldStartWithDefaultTransport(
        string fileName)
    {
        var path = FixturePath(fileName);
        var environment = ReadEnvironment(path);
        var template = File.ReadAllText(path);

        Assert.Equal(["HUB_PUBLIC_KEY"], environment.Keys);
        Assert.StartsWith("replace-", environment["HUB_PUBLIC_KEY"]);
        Assert.Contains("# ASPNETCORE_ENVIRONMENT=Production", template);
        Assert.Contains("# CITADEL_AGENT_PORT=9000", template);
        Assert.Contains("# CITADEL_AGENT_TLS_MODE=Direct", template);
        Assert.Contains(
            "# CITADEL_AGENT_TLS_CERTIFICATE_PATH=",
            template);
        Assert.DoesNotContain(
            "CITADEL_AGENT_TLS_CERTIFICATE_FORMAT",
            template);
        Assert.DoesNotContain(
            "CITADEL_AGENT_TLS_CERTIFICATE_PASSWORD_FILE",
            template);

        Apply(environment);
        using var settings = AgentTransportSettings.Load();

        Assert.False(settings.IsEdgeMode);
        Assert.Equal(AgentTlsMode.Disabled, settings.Mode);
        Assert.Equal(9000, settings.Port);
        Assert.Null(settings.Certificate);
    }

    [Theory]
    [InlineData(
        ".env.edge.example",
        "edge-agent",
        "https://citadel.example.com")]
    [InlineData(
        ".env.edge-build-agent.example",
        "edge-build-agent",
        "https://citadel.example.com:8444")]
    public void EdgeAgentTemplate_ShouldUseSecureOutboundTransport(
        string fileName,
        string expectedProfile,
        string expectedCoreUrl)
    {
        var path = FixturePath(fileName);
        var environment = ReadEnvironment(path);
        var template = File.ReadAllText(path);

        Assert.Equal("edge", environment["CITADEL_AGENT_MODE"]);
        Assert.Equal(expectedCoreUrl, environment["CITADEL_CORE_URL"]);
        Assert.StartsWith(
            "replace-",
            environment["CITADEL_EDGE_ENROLLMENT_TOKEN"]);
        if (expectedProfile == "edge-build-agent")
        {
            Assert.Equal(
                expectedProfile,
                environment["CITADEL_EDGE_AGENT_PROFILE"]);
        }
        else
        {
            Assert.DoesNotContain(
                "CITADEL_EDGE_AGENT_PROFILE",
                environment.Keys);
            Assert.Contains(
                "# CITADEL_EDGE_AGENT_PROFILE=edge-agent",
                template);
        }

        Assert.DoesNotContain(
            "ASPNETCORE_ENVIRONMENT",
            environment.Keys);
        Assert.DoesNotContain(
            "CITADEL_EDGE_AGENT_KEY_PATH",
            environment.Keys);
        Assert.DoesNotContain(
            "CITADEL_EDGE_IDENTITY_PATH",
            environment.Keys);
        Assert.Contains("# ASPNETCORE_ENVIRONMENT=Production", template);
        Assert.Contains(
            "# CITADEL_EDGE_CORE_CA_CERTIFICATE_PATH=",
            template);

        Apply(environment);
        var edgeOptions = EdgeAgentOptions.FromEnvironment();
        using var transportSettings = AgentTransportSettings.Load();

        Assert.Equal(expectedProfile, edgeOptions.Profile);
        Assert.Equal(expectedCoreUrl, edgeOptions.CoreUrl);
        Assert.False(edgeOptions.UsesInsecureCoreConnection);
        Assert.True(transportSettings.IsEdgeMode);
        Assert.Equal(AgentTlsMode.Disabled, transportSettings.Mode);
        Assert.Null(transportSettings.Certificate);
    }

    private static string FixturePath(string fileName)
        => Path.Combine(
            AppContext.BaseDirectory,
            "Fixtures",
            "Environment",
            fileName);

    private static Dictionary<string, string> ReadEnvironment(string path)
    {
        var environment = new Dictionary<string, string>(
            StringComparer.Ordinal);
        foreach (var sourceLine in File.ReadLines(path))
        {
            var line = sourceLine.Trim();
            if (line.Length == 0 || line.StartsWith('#'))
            {
                continue;
            }

            var separator = line.IndexOf('=');
            Assert.True(
                separator > 0,
                $"Invalid environment entry: {sourceLine}");
            var key = line[..separator].Trim();
            var value = line[(separator + 1)..];
            Assert.True(
                environment.TryAdd(key, value),
                $"Duplicate environment setting: {key}");
        }

        return environment;
    }

    private static void Apply(
        IReadOnlyDictionary<string, string> environment)
    {
        foreach (var (key, value) in environment)
        {
            Environment.SetEnvironmentVariable(key, value);
        }
    }
}
