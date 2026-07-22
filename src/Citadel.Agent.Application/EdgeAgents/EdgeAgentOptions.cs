namespace Application.EdgeAgents;

internal sealed record EdgeAgentOptions(
    string CoreUrl,
    string? EnrollmentToken,
    string KeyPath,
    string IdentityPath,
    string Profile)
{
    public const string ModeVariable = "CITADEL_AGENT_MODE";
    public const string ProfileVariable = "CITADEL_EDGE_AGENT_PROFILE";
    public const string CoreUrlVariable = "CITADEL_CORE_URL";
    public const string EnrollmentTokenVariable = "CITADEL_EDGE_ENROLLMENT_TOKEN";
    public const string AgentKeyPathVariable = "CITADEL_EDGE_AGENT_KEY_PATH";
    public const string IdentityPathVariable = "CITADEL_EDGE_IDENTITY_PATH";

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

        return new EdgeAgentOptions(
            coreUrl.TrimEnd('/'),
            Environment.GetEnvironmentVariable(EnrollmentTokenVariable),
            Environment.GetEnvironmentVariable(AgentKeyPathVariable) ?? DefaultKeyPath,
            Environment.GetEnvironmentVariable(IdentityPathVariable) ?? DefaultIdentityPath,
            Environment.GetEnvironmentVariable(ProfileVariable) ?? "edge-agent");
    }
}
