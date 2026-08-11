using Hosting.Common;

namespace Application.EdgeAgents;

internal static class EdgeAgentDefaults
{
    public const int ProtocolVersion = Constants.EdgeAgentProtocolVersion;
    public const int MaxEnvelopePayloadBytes = 16 * 1024 * 1024;
    public const int MaxConcurrentCommandsPerSession = 16;
    public const int CommandInputQueueCapacity = 256;

    public static readonly TimeSpan ReconnectInitialDelay = TimeSpan.FromSeconds(1);
    public static readonly TimeSpan ReconnectMaxDelay = TimeSpan.FromSeconds(60);
    public static readonly TimeSpan KeepAlivePingDelay = TimeSpan.FromSeconds(30);
    public static readonly TimeSpan KeepAlivePingTimeout = TimeSpan.FromSeconds(10);
    public static readonly TimeSpan HeartbeatInterval = TimeSpan.FromSeconds(30);
}
