using Application.Services;
using Citadel.Edge.V1;
using Google.Protobuf;
using Grpc.Core;
using Grpc.Net.Client;
using Hosting.Common;
using Hosting.Common.Security;
using Hosting.DockerClient.Services;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NSec.Cryptography;
using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Threading.Channels;

namespace Application.EdgeAgents;

internal sealed class EdgeAgentHostedService(
    EdgeAgentOptions options,
    EdgeAgentKeyStore keyStore,
    EdgeAgentEnrollmentState enrollmentState,
    EdgeCommandDispatcher dispatcher,
    CertificateTrust certificateTrust,
    IPlatformService platformService,
    ILogger<EdgeAgentHostedService> logger)
    : BackgroundService
{
    private static readonly SignatureAlgorithm SignatureAlgorithm = SignatureAlgorithm.Ed25519;
    internal const string CapabilitiesJson = "{\"commands\":[\"platform.checkHealth\",\"platform.getInfo\",\"platform.stats\",\"platform.events\",\"platform.prune\",\"containers.list\",\"containers.logs\",\"containers.inspect\",\"containers.create\",\"containers.patch\",\"containers.delete\",\"containers.stats\",\"containers.exec\",\"containers.execBinary\",\"images.get\",\"images.list\",\"images.inspect\",\"images.delete\",\"images.history\",\"images.exposedPorts\",\"images.distributionInspect\",\"images.pull\",\"images.build\",\"images.push\",\"images.checkBuildHost\",\"volumes.list\",\"volumes.inspect\",\"volumes.create\",\"volumes.delete\",\"networks.list\",\"networks.inspect\",\"networks.create\",\"networks.delete\",\"stacks.apply\",\"deployments.apply\",\"swarm.nodes.list\",\"swarm.nodes.inspect\",\"swarm.services.list\",\"swarm.services.inspect\",\"swarm.services.logs\",\"swarm.tasks.list\",\"swarm.tasks.inspect\",\"swarm.tasks.logs\",\"swarm.networks.list\",\"swarm.networks.inspect\",\"swarm.secrets.list\",\"swarm.secrets.inspect\",\"swarm.configs.list\",\"swarm.configs.inspect\"]}";
    internal const string SwarmNodeCapabilitiesJson = "{\"commands\":[\"platform.checkHealth\",\"platform.getInfo\",\"platform.stats\",\"platform.events\",\"containers.list\",\"containers.logs\",\"containers.inspect\",\"containers.patch\",\"containers.delete\",\"containers.stats\",\"containers.exec\",\"containers.createHelper\",\"containers.execBinaryHelper\",\"images.list\",\"images.inspect\",\"volumes.list\",\"volumes.inspect\",\"networks.list\",\"networks.inspect\"]}";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (options.UsesInsecureCoreConnection)
        {
            AppContext.SetSwitch(
                "System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport",
                true);
            logger.LogWarning(
                "Edge Agent is connecting to {CoreUrl} without TLS. Use HTTPS when traffic leaves a trusted private network",
                options.CoreUrl);
        }
        logger.LogInformation(
            "Starting Citadel Edge Agent profile {Profile}; core {CoreUrl}; key path {KeyPath}; identity path {IdentityPath}; enrollment token configured: {HasEnrollmentToken}",
            options.Profile,
            options.CoreUrl,
            options.KeyPath,
            options.IdentityPath,
            !string.IsNullOrWhiteSpace(options.EnrollmentToken));

        var backoffDelay = EdgeAgentDefaults.ReconnectInitialDelay;

        while (!stoppingToken.IsCancellationRequested)
        {
            var acceptedSession = false;
            try
            {
                acceptedSession = await RunConnectionAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (InvalidOperationException ex) when (ex.Message.Contains(EdgeAgentOptions.EnrollmentTokenVariable, StringComparison.Ordinal))
            {
                logger.LogError(ex, "Edge Agent cannot start without an enrollment token or persisted identity");
                return;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Edge Agent connection failed");
            }

            if (acceptedSession)
            {
                backoffDelay = EdgeAgentDefaults.ReconnectInitialDelay;
            }

            var delay = AddJitter(backoffDelay);
            logger.LogInformation("Edge Agent reconnecting in {DelaySeconds:n1}s", delay.TotalSeconds);
            await Task.Delay(delay, stoppingToken);
            backoffDelay = NextBackoff(backoffDelay);
        }
    }

    private async Task<bool> RunConnectionAsync(CancellationToken stoppingToken)
    {
        var dockerIdentity = await GetDockerIdentityAsync(stoppingToken);
        var handler = new SocketsHttpHandler
        {
            EnableMultipleHttp2Connections = true,
            KeepAlivePingDelay = EdgeAgentDefaults.KeepAlivePingDelay,
            KeepAlivePingTimeout = EdgeAgentDefaults.KeepAlivePingTimeout,
            KeepAlivePingPolicy = HttpKeepAlivePingPolicy.Always,
            PooledConnectionIdleTimeout = Timeout.InfiniteTimeSpan
        };
        certificateTrust.Configure(handler);

        using var grpcChannel = GrpcChannel.ForAddress(options.CoreUrl, new GrpcChannelOptions
        {
            MaxReceiveMessageSize = EdgeAgentDefaults.MaxEnvelopePayloadBytes,
            MaxSendMessageSize = EdgeAgentDefaults.MaxEnvelopePayloadBytes,
            HttpHandler = handler
        });
        var client = new EdgeAgentService.EdgeAgentServiceClient(grpcChannel);
        using var call = client.Connect(cancellationToken: stoppingToken);
        var outgoing = Channel.CreateBounded<AgentEnvelope>(
            Helpers.ChannelDefaultOptions(capacity: 512, singleWriter: false, singleReader: true));
        using var connectionCts = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        var runningCommands = new ConcurrentDictionary<string, RunningEdgeCommand>();

        var writer = WriteLoopAsync(outgoing.Reader, call.RequestStream, connectionCts.Token);
        var initialEnvelope = BuildInitialEnvelope(dockerIdentity);
        var usedPersistedIdentity = initialEnvelope.Hello is not null;
        await outgoing.Writer.WriteAsync(initialEnvelope, stoppingToken);

        Task? heartbeat = null;
        var sessionId = string.Empty;
        var acceptedSession = false;

        try
        {
            while (await call.ResponseStream.MoveNext(stoppingToken))
            {
                var envelope = call.ResponseStream.Current;

                if (envelope.AuthChallenge is { } challenge)
                {
                    await outgoing.Writer.WriteAsync(BuildChallengeResponse(challenge), stoppingToken);
                    continue;
                }

                if (envelope.SessionRejected is { } rejected)
                {
                    if (usedPersistedIdentity
                        && enrollmentState.HasEnrollmentToken
                        && (!options.IsSwarmNodeProfile
                            || rejected.Reason.Contains("revoked", StringComparison.OrdinalIgnoreCase)))
                    {
                        enrollmentState.ResetPersistedState($"Core rejected the persisted identity: {rejected.Reason}");
                    }

                    throw new InvalidOperationException($"Edge Agent session rejected: {rejected.Reason}");
                }

                if (envelope.SessionAccepted is { } accepted)
                {
                    acceptedSession = true;
                    sessionId = accepted.SessionId;
                    SaveIdentity(accepted);
                    heartbeat = HeartbeatLoopAsync(sessionId, dockerIdentity, outgoing.Writer, connectionCts.Token);
                    logger.LogInformation(
                        "Edge Agent profile {Profile} session {SessionId} accepted as {ResourceType} {ResourceId}",
                        options.Profile,
                        sessionId,
                        accepted.ResourceType,
                        accepted.ResourceId);
                    continue;
                }

                if (envelope.Command is { } command)
                {
                    if (string.IsNullOrWhiteSpace(sessionId))
                    {
                        continue;
                    }

                    if (command.Payload.Length > EdgeAgentDefaults.MaxEnvelopePayloadBytes)
                    {
                        await WriteCommandFailedAsync(command, sessionId, outgoing.Writer, "Edge command payload exceeded the maximum payload size.", stoppingToken);
                        continue;
                    }

                    if (runningCommands.Count >= EdgeAgentDefaults.MaxConcurrentCommandsPerSession)
                    {
                        await WriteCommandFailedAsync(command, sessionId, outgoing.Writer, "Edge Agent reached the maximum number of concurrent commands.", stoppingToken);
                        continue;
                    }

                    var commandCts = CancellationTokenSource.CreateLinkedTokenSource(connectionCts.Token);
                    if (command.TimeoutMs > 0)
                    {
                        commandCts.CancelAfter(TimeSpan.FromMilliseconds(command.TimeoutMs));
                    }

                    var input = Channel.CreateBounded<StreamInput>(
                        Helpers.ChannelDefaultOptions(
                            capacity: EdgeAgentDefaults.CommandInputQueueCapacity,
                            singleWriter: false,
                            singleReader: true));
                    runningCommands[command.CommandId] = new RunningEdgeCommand(commandCts, input);
                    _ = Task.Run(async () =>
                    {
                        try
                        {
                            logger.LogDebug("Starting Edge command {CommandId} {CommandKind}", command.CommandId, command.Kind);
                            await dispatcher.DispatchAsync(command, sessionId, outgoing.Writer, input.Reader, commandCts.Token);
                            logger.LogDebug("Finished Edge command {CommandId} {CommandKind}", command.CommandId, command.Kind);
                        }
                        catch (OperationCanceledException)
                        {
                            await WriteCommandFailedAsync(command, sessionId, outgoing.Writer, "Edge command timed out or was canceled.", CancellationToken.None);
                        }
                        finally
                        {
                            runningCommands.TryRemove(command.CommandId, out _);
                            input.Writer.TryComplete();
                            commandCts.Dispose();
                        }
                    }, CancellationToken.None);
                    continue;
                }

                if (envelope.StreamInput is { } streamInput && !string.IsNullOrWhiteSpace(envelope.CommandId))
                {
                    if (runningCommands.TryGetValue(envelope.CommandId, out var runningCommand))
                    {
                        if (streamInput.Payload.Length > EdgeAgentDefaults.MaxEnvelopePayloadBytes)
                        {
                            runningCommand.Input.Writer.TryComplete();
                            await runningCommand.CancellationTokenSource.CancelAsync();
                            continue;
                        }

                        if (!runningCommand.Input.Writer.TryWrite(streamInput))
                        {
                            runningCommand.Input.Writer.TryComplete();
                            await runningCommand.CancellationTokenSource.CancelAsync();
                        }
                    }
                    continue;
                }

                if (envelope.CancelCommand is not null && !string.IsNullOrWhiteSpace(envelope.CommandId))
                {
                    if (runningCommands.TryRemove(envelope.CommandId, out var runningCommand))
                    {
                        runningCommand.Input.Writer.TryComplete();
                        await runningCommand.CancellationTokenSource.CancelAsync();
                        runningCommand.CancellationTokenSource.Dispose();
                    }
                    continue;
                }

                if (envelope.Disconnect is { } disconnect)
                {
                    logger.LogInformation("Edge Agent session disconnected by core: {Reason}", disconnect.Reason);
                    break;
                }
            }
        }
        finally
        {
            await connectionCts.CancelAsync();
            outgoing.Writer.TryComplete();
            foreach (var runningCommand in runningCommands.Values)
            {
                runningCommand.Input.Writer.TryComplete();
                await runningCommand.CancellationTokenSource.CancelAsync();
                runningCommand.CancellationTokenSource.Dispose();
            }

            if (heartbeat is not null)
            {
                await SuppressCancellationAsync(heartbeat);
            }

            await SuppressCancellationAsync(writer);
        }

        return acceptedSession;
    }

    private AgentEnvelope BuildInitialEnvelope(LocalDockerIdentity dockerIdentity)
    {
        var capabilitiesJson = options.IsSwarmNodeProfile ? SwarmNodeCapabilitiesJson : CapabilitiesJson;
        var profile = options.IsSwarmNodeProfile
            ? Citadel.Edge.V1.EdgeAgentProfile.SwarmNode
            : Citadel.Edge.V1.EdgeAgentProfile.Ordinary;
        var identity = enrollmentState.LoadIdentity();
        if (identity is not null)
        {
            return new AgentEnvelope
            {
                EnvelopeId = Guid.CreateVersion7().ToString("D"),
                Hello = new AgentHello
                {
                    PlatformId = identity.PlatformId.ToString("D"),
                    ResourceType = ParseResourceType(identity.ResourceType),
                    ResourceId = (identity.ResourceId == Guid.Empty ? identity.PlatformId : identity.ResourceId).ToString("D"),
                    AgentId = identity.AgentId.ToString("D"),
                    AgentFingerprint = keyStore.Fingerprint,
                    Hostname = dockerIdentity.DockerHostname,
                    AgentVersion = ApplicationVersion.AgentVersion,
                    ProtocolVersion = EdgeAgentDefaults.ProtocolVersion,
                    CapabilitiesJson = capabilitiesJson,
                    DaemonId = dockerIdentity.DockerDaemonId,
                    Profile = profile,
                    ClusterId = dockerIdentity.ClusterId ?? string.Empty,
                    NodeId = dockerIdentity.DockerNodeId ?? string.Empty,
                    DockerHostname = dockerIdentity.DockerHostname,
                    SwarmRole = dockerIdentity.SwarmRole ?? string.Empty,
                    ServiceId = options.ServiceId ?? string.Empty,
                    TaskId = options.TaskId ?? string.Empty
                }
            };
        }

        var enrollmentCredential = options.ReadEnrollmentCredential();
        if (string.IsNullOrWhiteSpace(enrollmentCredential))
        {
            var source = options.IsSwarmNodeProfile
                ? EdgeAgentOptions.BootstrapFilePathVariable
                : EdgeAgentOptions.EnrollmentTokenVariable;
            throw new InvalidOperationException($"{source} must provide a credential until the Edge Agent identity is enrolled.");
        }

        return new AgentEnvelope
        {
            EnvelopeId = Guid.CreateVersion7().ToString("D"),
            EnrollmentRequest = new EnrollmentRequest
            {
                EnrollmentToken = enrollmentCredential,
                PublicKey = ByteString.CopyFrom(keyStore.PublicKey),
                Hostname = dockerIdentity.DockerHostname,
                AgentVersion = ApplicationVersion.AgentVersion,
                ProtocolVersion = EdgeAgentDefaults.ProtocolVersion,
                CapabilitiesJson = capabilitiesJson,
                DaemonId = dockerIdentity.DockerDaemonId,
                Profile = profile,
                ClusterId = dockerIdentity.ClusterId ?? string.Empty,
                NodeId = dockerIdentity.DockerNodeId ?? string.Empty,
                DockerHostname = dockerIdentity.DockerHostname,
                SwarmRole = dockerIdentity.SwarmRole ?? string.Empty,
                ServiceId = options.ServiceId ?? string.Empty,
                TaskId = options.TaskId ?? string.Empty
            }
        };
    }

    private async Task<LocalDockerIdentity> GetDockerIdentityAsync(
        CancellationToken cancellationToken)
    {
        var result = await platformService.GetPlatformInfo(cancellationToken);
        if (!result.IsSuccess(out var info, out var error)
            || string.IsNullOrWhiteSpace(info.Id)
            || string.IsNullOrWhiteSpace(info.Hostname))
        {
            throw new InvalidOperationException(
                $"Edge Agent could not read the Docker daemon identity: {error?.Message ?? "Docker returned incomplete system information."}");
        }

        if (!options.IsSwarmNodeProfile)
            return new LocalDockerIdentity(info.Id.Trim(), info.Hostname.Trim(), null, null, null);

        if (info.SwarmInfo is not { } swarm
            || !string.Equals(swarm.LocalNodeState, "active", StringComparison.OrdinalIgnoreCase)
            || string.IsNullOrWhiteSpace(swarm.NodeId))
        {
            throw new InvalidOperationException("The swarm-node Agent profile requires an active local Docker Swarm membership.");
        }
        if (string.IsNullOrWhiteSpace(options.InjectedClusterId)
            || (!string.IsNullOrWhiteSpace(swarm.ClusterId)
                && !string.Equals(swarm.ClusterId, options.InjectedClusterId, StringComparison.Ordinal)))
        {
            throw new InvalidOperationException("Docker cluster identity does not match the Swarm Service configuration.");
        }
        if (!string.Equals(swarm.NodeId, options.InjectedNodeId, StringComparison.Ordinal)
            || !string.Equals(info.Hostname, options.InjectedNodeHostname, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Docker node identity does not match the Swarm Service task templates.");
        }

        return new LocalDockerIdentity(
            info.Id.Trim(),
            info.Hostname.Trim(),
            options.InjectedClusterId.Trim(),
            swarm.NodeId.Trim(),
            swarm.ControlAvailable ? "manager" : "worker");
    }

    private AgentEnvelope BuildChallengeResponse(AuthChallenge challenge)
    {
        var nonce = challenge.Nonce.ToByteArray();
        var payload = EdgeAgentChallengeSigning.BuildPayload(challenge.TimestampUnixSeconds, nonce);
        var signature = SignatureAlgorithm.Sign(keyStore.PrivateKey, payload);
        CryptographicOperations.ZeroMemory(payload);

        return new AgentEnvelope
        {
            EnvelopeId = Guid.CreateVersion7().ToString("D"),
            AuthChallengeResponse = new AuthChallengeResponse
            {
                Nonce = ByteString.CopyFrom(nonce),
                TimestampUnixSeconds = challenge.TimestampUnixSeconds,
                Signature = ByteString.CopyFrom(signature)
            }
        };
    }

    private void SaveIdentity(SessionAccepted accepted)
    {
        if (!Guid.TryParse(accepted.PlatformId, out var platformId) ||
            !Guid.TryParse(accepted.AgentId, out var agentId))
        {
            throw new InvalidOperationException("Core accepted the Edge Agent session with invalid identity values.");
        }

        var resourceType = accepted.ResourceType == EdgeAgentResourceType.BuildAgentPool
            ? "BuildAgentPool"
            : "Platform";
        var resourceIdText = string.IsNullOrWhiteSpace(accepted.ResourceId) ? accepted.PlatformId : accepted.ResourceId;
        if (!Guid.TryParse(resourceIdText, out var resourceId))
        {
            throw new InvalidOperationException("Core accepted the Edge Agent session with invalid target values.");
        }

        enrollmentState.SaveIdentity(platformId, resourceType, resourceId, agentId, keyStore.Fingerprint);
    }

    private async Task HeartbeatLoopAsync(
        string sessionId,
        LocalDockerIdentity dockerIdentity,
        ChannelWriter<AgentEnvelope> outgoing,
        CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            string? dockerVersion = null;
            var dockerReachable = false;
            var versionResult = await platformService.GetDockerVersion(cancellationToken);
            if (versionResult.IsSuccess(out var version))
            {
                dockerReachable = true;
                dockerVersion = version;
            }

            await outgoing.WriteAsync(new AgentEnvelope
            {
                EnvelopeId = Guid.CreateVersion7().ToString("D"),
                SessionId = sessionId,
                Heartbeat = new AgentHeartbeat
                {
                    DockerReachable = dockerReachable,
                    DockerVersion = dockerVersion ?? string.Empty,
                    Hostname = dockerIdentity.DockerHostname,
                    AgentVersion = ApplicationVersion.AgentVersion,
                    CapabilitiesJson = options.IsSwarmNodeProfile ? SwarmNodeCapabilitiesJson : CapabilitiesJson,
                    DaemonId = dockerIdentity.DockerDaemonId,
                    ClusterId = dockerIdentity.ClusterId ?? string.Empty,
                    NodeId = dockerIdentity.DockerNodeId ?? string.Empty,
                    DockerHostname = dockerIdentity.DockerHostname,
                    ServiceId = options.ServiceId ?? string.Empty,
                    TaskId = options.TaskId ?? string.Empty,
                    SwarmRole = dockerIdentity.SwarmRole ?? string.Empty
                }
            }, cancellationToken);

            await Task.Delay(EdgeAgentDefaults.HeartbeatInterval, cancellationToken);
        }
    }

    private static Task WriteCommandFailedAsync(
        EdgeCommand command,
        string sessionId,
        ChannelWriter<AgentEnvelope> outgoing,
        string message,
        CancellationToken cancellationToken)
        => outgoing.WriteAsync(new AgentEnvelope
        {
            EnvelopeId = Guid.CreateVersion7().ToString("D"),
            SessionId = sessionId,
            CommandId = command.CommandId,
            CommandFailed = new CommandFailed
            {
                Message = message,
                Code = "command_failed"
            }
        }, cancellationToken).AsTask();

    private static TimeSpan NextBackoff(TimeSpan currentDelay)
    {
        var nextSeconds = Math.Min(currentDelay.TotalSeconds * 2, EdgeAgentDefaults.ReconnectMaxDelay.TotalSeconds);
        return TimeSpan.FromSeconds(nextSeconds);
    }

    private static TimeSpan AddJitter(TimeSpan delay)
    {
        var jitterFactor = 0.8 + (Random.Shared.NextDouble() * 0.4);
        return TimeSpan.FromMilliseconds(delay.TotalMilliseconds * jitterFactor);
    }

    private static EdgeAgentResourceType ParseResourceType(string? resourceType)
        => string.Equals(resourceType, "BuildAgentPool", StringComparison.OrdinalIgnoreCase)
            ? EdgeAgentResourceType.BuildAgentPool
            : EdgeAgentResourceType.Platform;

    private static async Task WriteLoopAsync(
        ChannelReader<AgentEnvelope> outgoing,
        IClientStreamWriter<AgentEnvelope> requestStream,
        CancellationToken cancellationToken)
    {
        try
        {
            await foreach (var envelope in outgoing.ReadAllAsync(cancellationToken))
            {
                await requestStream.WriteAsync(envelope, cancellationToken);
            }
        }
        finally
        {
            await requestStream.CompleteAsync();
        }
    }

    private static async Task SuppressCancellationAsync(Task task)
    {
        try
        {
            await task;
        }
        catch (OperationCanceledException)
        {
        }
        catch (RpcException)
        {
        }
        catch (InvalidOperationException)
        {
        }
    }

    private sealed record RunningEdgeCommand(
        CancellationTokenSource CancellationTokenSource,
        Channel<StreamInput> Input);

    private sealed record LocalDockerIdentity(
        string DockerDaemonId,
        string DockerHostname,
        string? ClusterId,
        string? DockerNodeId,
        string? SwarmRole);
}
