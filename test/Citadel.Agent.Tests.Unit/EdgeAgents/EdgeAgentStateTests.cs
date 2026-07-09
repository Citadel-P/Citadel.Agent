using Application.EdgeAgents;

namespace Tests.Unit.EdgeAgents;

public sealed class EdgeAgentStateTests : IDisposable
{
    private readonly string tempDirectory = Path.Combine(Path.GetTempPath(), $"citadel-agent-tests-{Guid.NewGuid():N}");
    private readonly Dictionary<string, string?> originalEnvironment = new(StringComparer.Ordinal);

    public void Dispose()
    {
        RestoreEnvironment();

        if (Directory.Exists(tempDirectory))
        {
            Directory.Delete(tempDirectory, recursive: true);
        }
    }

    [Fact]
    public void FromEnvironment_ShouldTrimCoreUrlAndUseDefaultPaths()
    {
        SetEnvironment(EdgeAgentOptions.CoreUrlVariable, "http://localhost:8001/");
        SetEnvironment(EdgeAgentOptions.EnrollmentTokenVariable, "token-1");
        SetEnvironment(EdgeAgentOptions.AgentKeyPathVariable, null);
        SetEnvironment(EdgeAgentOptions.IdentityPathVariable, null);

        var options = EdgeAgentOptions.FromEnvironment();

        Assert.Equal("http://localhost:8001", options.CoreUrl);
        Assert.Equal("token-1", options.EnrollmentToken);
        Assert.Equal("/app/data/edge-agent.key", options.KeyPath);
        Assert.Equal("/app/data/edge-agent.identity.json", options.IdentityPath);
    }

    [Fact]
    public void FromEnvironment_ShouldThrow_WhenCoreUrlIsMissing()
    {
        SetEnvironment(EdgeAgentOptions.CoreUrlVariable, null);

        var ex = Assert.Throws<InvalidOperationException>(EdgeAgentOptions.FromEnvironment);

        Assert.Contains(EdgeAgentOptions.CoreUrlVariable, ex.Message);
    }

    [Fact]
    public void IsEdgeMode_ShouldBeCaseInsensitive()
    {
        SetEnvironment(EdgeAgentOptions.ModeVariable, "EDGE");

        Assert.True(EdgeAgentOptions.IsEdgeMode());
    }

    [Fact]
    public void KeyStore_ShouldPersistKeyAndStableFingerprint()
    {
        var options = CreateOptions();

        byte[] firstPublicKey;
        string firstFingerprint;
        using (var keyStore = new EdgeAgentKeyStore(options))
        {
            firstPublicKey = keyStore.PublicKey;
            firstFingerprint = keyStore.Fingerprint;
        }

        using var secondKeyStore = new EdgeAgentKeyStore(options);

        Assert.True(File.Exists(options.KeyPath));
        Assert.Equal(firstPublicKey, secondKeyStore.PublicKey);
        Assert.Equal(firstFingerprint, secondKeyStore.Fingerprint);
        Assert.StartsWith("SHA256:", firstFingerprint);
    }

    [Fact]
    public void IdentityStore_ShouldRoundTripIdentity()
    {
        var options = CreateOptions();
        var store = new EdgeAgentIdentityStore(options);
        var identity = new EdgeAgentIdentity(Guid.CreateVersion7(), Guid.CreateVersion7(), "SHA256:test");

        store.Save(identity);
        var loaded = store.Load();

        Assert.Equal(identity, loaded);
    }

    private EdgeAgentOptions CreateOptions()
        => new(
            "http://localhost:8001",
            "token-1",
            Path.Combine(tempDirectory, "edge-agent.key"),
            Path.Combine(tempDirectory, "edge-agent.identity.json"));

    private void SetEnvironment(string name, string? value)
    {
        originalEnvironment.TryAdd(name, Environment.GetEnvironmentVariable(name));
        Environment.SetEnvironmentVariable(name, value);
    }

    private void RestoreEnvironment()
    {
        foreach (var (name, value) in originalEnvironment)
        {
            Environment.SetEnvironmentVariable(name, value);
        }
    }
}
