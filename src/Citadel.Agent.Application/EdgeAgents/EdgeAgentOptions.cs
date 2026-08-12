namespace Application.EdgeAgents;

public sealed record EdgeAgentOptions(
    string CoreUrl,
    string? EnrollmentToken,
    string KeyPath,
    string IdentityPath,
    string Profile,
    string? CoreCaCertificatePath,
    string? BootstrapFilePath = null,
    string? PlatformId = null,
    string? ServiceId = null,
    string? TaskId = null,
    string? InjectedNodeId = null,
    string? InjectedNodeHostname = null,
    string? InjectedClusterId = null)
{
    public const string ModeVariable = "CITADEL_AGENT_MODE";
    public const string ProfileVariable = "CITADEL_EDGE_AGENT_PROFILE";
    public const string CoreUrlVariable = "CITADEL_CORE_URL";
    public const string EnrollmentTokenVariable = "CITADEL_EDGE_ENROLLMENT_TOKEN";
    public const string BootstrapFilePathVariable = "CITADEL_EDGE_BOOTSTRAP_FILE";
    public const string PlatformIdVariable = "CITADEL_PLATFORM_ID";
    public const string ServiceIdVariable = "CITADEL_SWARM_SERVICE_ID";
    public const string TaskIdVariable = "CITADEL_SWARM_TASK_ID";
    public const string NodeIdVariable = "CITADEL_SWARM_NODE_ID";
    public const string NodeHostnameVariable = "CITADEL_SWARM_NODE_HOSTNAME";
    public const string ClusterIdVariable = "CITADEL_SWARM_CLUSTER_ID";
    public const string AgentKeyPathVariable = "CITADEL_EDGE_AGENT_KEY_PATH";
    public const string IdentityPathVariable = "CITADEL_EDGE_IDENTITY_PATH";
    public const string CoreCaCertificatePathVariable =
        "CITADEL_EDGE_CORE_CA_CERTIFICATE_PATH";

    private const string EdgeMode = "edge";
    private const string DefaultKeyPath = "/app/data/edge-agent.key";
    private const string DefaultIdentityPath = "/app/data/edge-agent.identity.json";

    public static bool IsEdgeMode()
        => string.Equals(Environment.GetEnvironmentVariable(ModeVariable), EdgeMode, StringComparison.OrdinalIgnoreCase);

    public static EdgeAgentOptions FromEnvironment()
    {
        var coreUrl = Environment.GetEnvironmentVariable(CoreUrlVariable);
        if (string.IsNullOrWhiteSpace(coreUrl))
        {
            throw new InvalidOperationException($"{CoreUrlVariable} is required when {ModeVariable}={EdgeMode}.");
        }

        if (!Uri.TryCreate(coreUrl.Trim(), UriKind.Absolute, out var coreUri)
            || string.IsNullOrWhiteSpace(coreUri.Host)
            || (coreUri.Scheme != Uri.UriSchemeHttp
                && coreUri.Scheme != Uri.UriSchemeHttps)
            || !string.IsNullOrEmpty(coreUri.UserInfo)
            || !string.IsNullOrEmpty(coreUri.Query)
            || !string.IsNullOrEmpty(coreUri.Fragment)
            || coreUri.AbsolutePath != "/")
        {
            throw new InvalidOperationException(
                $"{CoreUrlVariable} must be an absolute HTTP or HTTPS origin without credentials, path, query, or fragment.");
        }

        var caCertificatePath = NormalizeOptional(
            Environment.GetEnvironmentVariable(
                CoreCaCertificatePathVariable));
        if (coreUri.Scheme == Uri.UriSchemeHttp
            && caCertificatePath is not null)
        {
            throw new InvalidOperationException(
                $"{CoreCaCertificatePathVariable} is not valid for an insecure Core URL.");
        }

        var profile = NormalizeOptional(Environment.GetEnvironmentVariable(ProfileVariable)) ?? "edge-agent";
        if (!string.Equals(profile, "edge-agent", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(profile, "edge-build-agent", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(profile, "swarm-node", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"{ProfileVariable} must be 'edge-agent', 'edge-build-agent', or 'swarm-node'.");
        }

        var bootstrapFilePath = NormalizeOptional(Environment.GetEnvironmentVariable(BootstrapFilePathVariable));
        var platformId = NormalizeOptional(Environment.GetEnvironmentVariable(PlatformIdVariable));
        var serviceId = NormalizeOptional(Environment.GetEnvironmentVariable(ServiceIdVariable));
        var taskId = NormalizeOptional(Environment.GetEnvironmentVariable(TaskIdVariable));
        var nodeId = NormalizeOptional(Environment.GetEnvironmentVariable(NodeIdVariable));
        var nodeHostname = NormalizeOptional(Environment.GetEnvironmentVariable(NodeHostnameVariable));
        var clusterId = NormalizeOptional(Environment.GetEnvironmentVariable(ClusterIdVariable));
        if (string.Equals(profile, "swarm-node", StringComparison.OrdinalIgnoreCase)
            && (bootstrapFilePath is null || platformId is null || serviceId is null || taskId is null || nodeId is null || nodeHostname is null || clusterId is null))
        {
            throw new InvalidOperationException(
                $"{BootstrapFilePathVariable}, {PlatformIdVariable}, {ServiceIdVariable}, {TaskIdVariable}, {NodeIdVariable}, {NodeHostnameVariable}, and {ClusterIdVariable} are required for the swarm-node profile.");
        }

        return new EdgeAgentOptions(
            coreUri.GetLeftPart(UriPartial.Authority),
            Environment.GetEnvironmentVariable(EnrollmentTokenVariable),
            Environment.GetEnvironmentVariable(AgentKeyPathVariable) ?? DefaultKeyPath,
            Environment.GetEnvironmentVariable(IdentityPathVariable) ?? DefaultIdentityPath,
            profile,
            caCertificatePath,
            bootstrapFilePath,
            platformId,
            serviceId,
            taskId,
            nodeId,
            nodeHostname,
            clusterId);
    }

    public bool UsesInsecureCoreConnection
        => Uri.TryCreate(CoreUrl, UriKind.Absolute, out var uri)
           && uri.Scheme == Uri.UriSchemeHttp;

    public bool IsSwarmNodeProfile
        => string.Equals(Profile, "swarm-node", StringComparison.OrdinalIgnoreCase);

    public string? ReadEnrollmentCredential()
    {
        if (!IsSwarmNodeProfile)
            return NormalizeOptional(EnrollmentToken);
        if (string.IsNullOrWhiteSpace(BootstrapFilePath) || !File.Exists(BootstrapFilePath))
            return null;

        return NormalizeOptional(File.ReadAllText(BootstrapFilePath));
    }

    private static string? NormalizeOptional(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
