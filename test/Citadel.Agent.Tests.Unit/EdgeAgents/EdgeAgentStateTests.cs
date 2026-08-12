using Application.EdgeAgents;
using Microsoft.Extensions.Logging.Abstractions;

namespace Tests.Unit.EdgeAgents;

[Collection(EnvironmentVariableCollection.Name)]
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
        SetEnvironment(
            EdgeAgentOptions.CoreCaCertificatePathVariable,
            null);

        var options = EdgeAgentOptions.FromEnvironment();

        Assert.Equal("http://localhost:8001", options.CoreUrl);
        Assert.Equal("token-1", options.EnrollmentToken);
        Assert.Equal("/app/data/edge-agent.key", options.KeyPath);
        Assert.Equal("/app/data/edge-agent.identity.json", options.IdentityPath);
        Assert.True(options.UsesInsecureCoreConnection);
    }

    [Fact]
    public void FromEnvironment_ShouldRejectCaCertificateForHttp()
    {
        SetEnvironment(
            EdgeAgentOptions.CoreUrlVariable,
            "http://localhost:8001");
        SetEnvironment(
            EdgeAgentOptions.CoreCaCertificatePathVariable,
            "/etc/citadel/tls/core-ca.pem");

        var ex = Assert.Throws<InvalidOperationException>(
            EdgeAgentOptions.FromEnvironment);

        Assert.Contains(
            EdgeAgentOptions.CoreCaCertificatePathVariable,
            ex.Message);
    }

    [Fact]
    public void FromEnvironment_ShouldUseHttpsWithoutInsecureOverride()
    {
        SetEnvironment(
            EdgeAgentOptions.CoreUrlVariable,
            "https://citadel.example.com:8444/");
        SetEnvironment(
            EdgeAgentOptions.CoreCaCertificatePathVariable,
            " /etc/citadel/tls/core-ca.pem ");

        var options = EdgeAgentOptions.FromEnvironment();

        Assert.Equal(
            "https://citadel.example.com:8444",
            options.CoreUrl);
        Assert.Equal(
            "/etc/citadel/tls/core-ca.pem",
            options.CoreCaCertificatePath);
        Assert.False(options.UsesInsecureCoreConnection);
    }

    [Fact]
    public void FromEnvironment_ShouldRequireAndReadSwarmClusterIdentity()
    {
        SetEnvironment(EdgeAgentOptions.CoreUrlVariable, "https://citadel.example.com");
        SetEnvironment(EdgeAgentOptions.ProfileVariable, "swarm-node");
        SetEnvironment(EdgeAgentOptions.BootstrapFilePathVariable, "/run/secrets/bootstrap");
        SetEnvironment(EdgeAgentOptions.PlatformIdVariable, Guid.CreateVersion7().ToString("D"));
        SetEnvironment(EdgeAgentOptions.ServiceIdVariable, "service-1");
        SetEnvironment(EdgeAgentOptions.TaskIdVariable, "task-1");
        SetEnvironment(EdgeAgentOptions.NodeIdVariable, "node-1");
        SetEnvironment(EdgeAgentOptions.NodeHostnameVariable, "worker-1");
        SetEnvironment(EdgeAgentOptions.ClusterIdVariable, null);

        var exception = Assert.Throws<InvalidOperationException>(EdgeAgentOptions.FromEnvironment);
        Assert.Contains(EdgeAgentOptions.ClusterIdVariable, exception.Message);

        SetEnvironment(EdgeAgentOptions.ClusterIdVariable, " cluster-1 ");
        var options = EdgeAgentOptions.FromEnvironment();

        Assert.Equal("cluster-1", options.InjectedClusterId);
    }

    [Fact]
    public void FromEnvironment_ShouldThrow_WhenCoreUrlIsMissing()
    {
        SetEnvironment(EdgeAgentOptions.CoreUrlVariable, null);

        var ex = Assert.Throws<InvalidOperationException>(EdgeAgentOptions.FromEnvironment);

        Assert.Contains(EdgeAgentOptions.CoreUrlVariable, ex.Message);
    }

    [Theory]
    [InlineData("https://user:password@citadel.example.com")]
    [InlineData("https://citadel.example.com/grpc")]
    [InlineData("https://citadel.example.com?token=secret")]
    public void FromEnvironment_ShouldRejectNonOriginCoreUrl(
        string coreUrl)
    {
        SetEnvironment(EdgeAgentOptions.CoreUrlVariable, coreUrl);

        var exception = Assert.Throws<InvalidOperationException>(
            EdgeAgentOptions.FromEnvironment);

        Assert.Contains("without credentials", exception.Message);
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
        var platformId = Guid.CreateVersion7();
        var identity = new EdgeAgentIdentity(platformId, "Platform", platformId, Guid.CreateVersion7(), "SHA256:test");

        store.Save(identity);
        var loaded = store.Load();

        Assert.Equal(identity, loaded);
    }

    [Fact]
    public void EnrollmentState_ShouldSaveIdentityWithEnrollmentTokenFingerprint()
    {
        var options = CreateOptions();
        using var keyStore = new EdgeAgentKeyStore(options);
        var identityStore = new EdgeAgentIdentityStore(options);
        var state = new EdgeAgentEnrollmentState(
            options,
            keyStore,
            identityStore,
            NullLogger<EdgeAgentEnrollmentState>.Instance);

        var platformId = Guid.CreateVersion7();
        var agentId = Guid.CreateVersion7();
        state.SaveIdentity(platformId, "Platform", platformId, agentId, "SHA256:agent");

        var loaded = identityStore.Load();

        Assert.NotNull(loaded);
        Assert.Equal(platformId, loaded.PlatformId);
        Assert.Equal(agentId, loaded.AgentId);
        Assert.Equal("SHA256:agent", loaded.AgentFingerprint);
        Assert.Equal(
            EdgeAgentEnrollmentState.FingerprintEnrollmentToken("token-1"),
            loaded.EnrollmentTokenFingerprint);
    }

    [Fact]
    public void EnrollmentState_ShouldClearIdentityAndKey_WhenEnrollmentTokenChanges()
    {
        var options = CreateOptions();
        var identityStore = new EdgeAgentIdentityStore(options);
        identityStore.Save(new EdgeAgentIdentity(
            Guid.CreateVersion7(),
            "Platform",
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            "SHA256:agent",
            EdgeAgentEnrollmentState.FingerprintEnrollmentToken("token-1")));

        using (var originalKeyStore = new EdgeAgentKeyStore(options))
        {
            _ = originalKeyStore.PublicKey;
        }

        var changedOptions = options with { EnrollmentToken = "token-2" };
        using var keyStore = new EdgeAgentKeyStore(changedOptions);
        var state = new EdgeAgentEnrollmentState(
            changedOptions,
            keyStore,
            identityStore,
            NullLogger<EdgeAgentEnrollmentState>.Instance);

        var identity = state.LoadIdentity();

        Assert.Null(identity);
        Assert.False(File.Exists(options.IdentityPath));
        Assert.False(File.Exists(options.KeyPath));
    }

    [Fact]
    public void EnrollmentState_ShouldKeepLegacyIdentity_WhenEnrollmentTokenFingerprintIsMissing()
    {
        var options = CreateOptions();
        var identityStore = new EdgeAgentIdentityStore(options);
        var legacyIdentity = new EdgeAgentIdentity(
            Guid.CreateVersion7(),
            "Platform",
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            "SHA256:agent");
        identityStore.Save(legacyIdentity);

        using var keyStore = new EdgeAgentKeyStore(options);
        var state = new EdgeAgentEnrollmentState(
            options with { EnrollmentToken = "token-2" },
            keyStore,
            identityStore,
            NullLogger<EdgeAgentEnrollmentState>.Instance);

        var identity = state.LoadIdentity();

        Assert.Equal(legacyIdentity, identity);
        Assert.True(File.Exists(options.IdentityPath));
    }

    [Fact]
    public void EnrollmentState_ShouldKeepSwarmNodeIdentityAndKey_WhenBootstrapRotates()
    {
        var bootstrapPath = Path.Combine(tempDirectory, "bootstrap-token");
        Directory.CreateDirectory(tempDirectory);
        File.WriteAllText(bootstrapPath, "bootstrap-1");
        var options = CreateOptions() with
        {
            Profile = "swarm-node",
            EnrollmentToken = null,
            BootstrapFilePath = bootstrapPath,
            PlatformId = Guid.CreateVersion7().ToString("D"),
            ServiceId = "service-1",
            TaskId = "task-1",
            InjectedNodeId = "node-1",
            InjectedNodeHostname = "worker-1"
        };
        var identityStore = new EdgeAgentIdentityStore(options);

        byte[] originalPublicKey;
        using (var keyStore = new EdgeAgentKeyStore(options))
        {
            originalPublicKey = keyStore.PublicKey;
            var state = new EdgeAgentEnrollmentState(
                options,
                keyStore,
                identityStore,
                NullLogger<EdgeAgentEnrollmentState>.Instance);
            var platformId = Guid.Parse(options.PlatformId);
            state.SaveIdentity(platformId, "Platform", platformId, Guid.CreateVersion7(), keyStore.Fingerprint);
        }

        File.WriteAllText(bootstrapPath, "bootstrap-2");

        using var rotatedKeyStore = new EdgeAgentKeyStore(options);
        var rotatedState = new EdgeAgentEnrollmentState(
            options,
            rotatedKeyStore,
            identityStore,
            NullLogger<EdgeAgentEnrollmentState>.Instance);

        Assert.NotNull(rotatedState.LoadIdentity());
        Assert.Equal(originalPublicKey, rotatedKeyStore.PublicKey);
        Assert.True(File.Exists(options.IdentityPath));
        Assert.True(File.Exists(options.KeyPath));
    }

    [Fact]
    public void IdentityStore_ShouldQuarantineCorruptIdentity()
    {
        var options = CreateOptions();
        Directory.CreateDirectory(tempDirectory);
        File.WriteAllText(options.IdentityPath, "not-json");

        var store = new EdgeAgentIdentityStore(options);

        Assert.Throws<InvalidDataException>(store.Load);
        Assert.False(File.Exists(options.IdentityPath));
        Assert.Single(Directory.GetFiles(tempDirectory, "edge-agent.identity.json.corrupt-*"));
    }

    [Fact]
    public void KeyStore_ShouldQuarantineCorruptKey()
    {
        var options = CreateOptions();
        Directory.CreateDirectory(tempDirectory);
        File.WriteAllBytes(options.KeyPath, [1, 2, 3]);

        using var keyStore = new EdgeAgentKeyStore(options);

        Assert.Throws<InvalidDataException>(() => _ = keyStore.PublicKey);
        Assert.False(File.Exists(options.KeyPath));
        Assert.Single(Directory.GetFiles(tempDirectory, "edge-agent.key.corrupt-*"));
    }

    private EdgeAgentOptions CreateOptions(string? enrollmentToken = "token-1")
        => new(
            "http://localhost:8001",
            enrollmentToken,
            Path.Combine(tempDirectory, "edge-agent.key"),
            Path.Combine(tempDirectory, "edge-agent.identity.json"),
            "edge-agent",
            CoreCaCertificatePath: null);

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
