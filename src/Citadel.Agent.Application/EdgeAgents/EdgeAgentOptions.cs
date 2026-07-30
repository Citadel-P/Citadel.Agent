namespace Application.EdgeAgents;

public sealed record EdgeAgentOptions(
    string CoreUrl,
    string? EnrollmentToken,
    string KeyPath,
    string IdentityPath,
    string Profile,
    string? CoreCaCertificatePath)
{
    public const string ModeVariable = "CITADEL_AGENT_MODE";
    public const string ProfileVariable = "CITADEL_EDGE_AGENT_PROFILE";
    public const string CoreUrlVariable = "CITADEL_CORE_URL";
    public const string EnrollmentTokenVariable = "CITADEL_EDGE_ENROLLMENT_TOKEN";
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

        return new EdgeAgentOptions(
            coreUri.GetLeftPart(UriPartial.Authority),
            Environment.GetEnvironmentVariable(EnrollmentTokenVariable),
            Environment.GetEnvironmentVariable(AgentKeyPathVariable) ?? DefaultKeyPath,
            Environment.GetEnvironmentVariable(IdentityPathVariable) ?? DefaultIdentityPath,
            Environment.GetEnvironmentVariable(ProfileVariable) ?? "edge-agent",
            caCertificatePath);
    }

    public bool UsesInsecureCoreConnection
        => Uri.TryCreate(CoreUrl, UriKind.Absolute, out var uri)
           && uri.Scheme == Uri.UriSchemeHttp;

    private static string? NormalizeOptional(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
