using Application.EdgeAgents;
using Hosting.Common.Security;

namespace Agent.WebApi.Transport;

public enum AgentTlsMode
{
    Direct,
    Disabled
}

internal sealed class AgentTransportSettings : IDisposable
{
    private const int DefaultPort = 9000;

    private AgentTransportSettings(
        bool isEdgeMode,
        AgentTlsMode mode,
        int port,
        ServerCertificate? certificate)
    {
        IsEdgeMode = isEdgeMode;
        Mode = mode;
        Port = port;
        Certificate = certificate;
    }

    public bool IsEdgeMode { get; }
    public AgentTlsMode Mode { get; }
    public int Port { get; }
    public ServerCertificate? Certificate { get; }

    public static AgentTransportSettings Load()
    {
        var port = ParsePort(
            Environment.GetEnvironmentVariable("CITADEL_AGENT_PORT"));
        if (EdgeAgentOptions.IsEdgeMode())
        {
            return new AgentTransportSettings(
                isEdgeMode: true,
                AgentTlsMode.Disabled,
                port,
                certificate: null);
        }

        var modeText = Environment.GetEnvironmentVariable(
            "CITADEL_AGENT_TLS_MODE");
        if (string.IsNullOrWhiteSpace(modeText))
        {
            modeText = nameof(AgentTlsMode.Disabled);
        }

        modeText = modeText.Trim();
        if (int.TryParse(modeText, out _)
            || !Enum.TryParse<AgentTlsMode>(
                modeText,
                ignoreCase: true,
                out var mode)
            || !Enum.IsDefined(mode))
        {
            throw new InvalidOperationException(
                "CITADEL_AGENT_TLS_MODE must be Direct or Disabled.");
        }

        var certificateEnvironmentValues = new[]
        {
            Environment.GetEnvironmentVariable(
                "CITADEL_AGENT_TLS_CERTIFICATE_PATH"),
            Environment.GetEnvironmentVariable(
                "CITADEL_AGENT_TLS_PRIVATE_KEY_PATH")
        };

        if (mode == AgentTlsMode.Disabled)
        {
            if (certificateEnvironmentValues.Any(
                    value => !string.IsNullOrWhiteSpace(value)))
            {
                throw new InvalidOperationException(
                    "Agent TLS certificate settings are not valid when CITADEL_AGENT_TLS_MODE=Disabled.");
            }

            return new AgentTransportSettings(
                isEdgeMode: false,
                mode,
                port,
                certificate: null);
        }

        return new AgentTransportSettings(
            isEdgeMode: false,
            mode,
            port,
            ServerCertificate.Load(
                Environment.GetEnvironmentVariable(
                    "CITADEL_AGENT_TLS_CERTIFICATE_PATH"),
                Environment.GetEnvironmentVariable(
                    "CITADEL_AGENT_TLS_PRIVATE_KEY_PATH")));
    }

    public void Dispose() => Certificate?.Dispose();

    private static int ParsePort(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return DefaultPort;
        }

        if (!int.TryParse(value, out var port)
            || port is < 1 or > 65535)
        {
            throw new InvalidOperationException(
                "CITADEL_AGENT_PORT must be a valid TCP port.");
        }

        return port;
    }
}
