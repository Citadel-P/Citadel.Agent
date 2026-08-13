using Application.Mappers;
using Citadel.Containers.V1;
using Citadel.Deployments.V1;
using Citadel.Edge.V1;
using Citadel.Images.V1;
using Citadel.Networks.V1;
using Citadel.Platforms.V1;
using Citadel.Stacks.V1;
using Citadel.Swarm.V1;
using Citadel.Volumes.V1;
using Google.Protobuf;
using Google.Protobuf.WellKnownTypes;
using Hosting.DockerClient;
using Hosting.DockerClient.Models.Containers;
using Hosting.DockerClient.Models.Deployments;
using Hosting.DockerClient.Models.Images;
using Hosting.DockerClient.Models.Networks;
using Hosting.DockerClient.Models.Stacks;
using Hosting.DockerClient.Models.Swarm;
using Hosting.DockerClient.Models.Volumes;
using Hosting.DockerClient.Services;
using LightResults;
using Microsoft.Extensions.Logging;
using System.Threading.Channels;
using ContainerAction = Hosting.DockerClient.Models.Containers.ContainerAction;
using ContainerRestartPolicy = Citadel.Deployments.V1.ContainerRestartPolicy;
using DeleteImageCommand = Hosting.DockerClient.Models.Images.DeleteImageCommand;

namespace Application.EdgeAgents;

internal sealed class EdgeCommandDispatcher(
    IPlatformService platformService,
    IMonitorEventsService monitorEventsService,
    IContainerService containerService,
    IImageService imageService,
    IVolumeService volumeService,
    INetworkService networkService,
    IStackService stackService,
    ISwarmService swarmService,
    IDeploymentService deploymentService,
    EdgeAgentOptions options,
    ILogger<EdgeCommandDispatcher> logger)
{
    public async Task DispatchAsync(
        EdgeCommand command,
        string sessionId,
        ChannelWriter<AgentEnvelope> outgoing,
        ChannelReader<StreamInput> input,
        CancellationToken cancellationToken)
    {
        if (options.IsSwarmNodeProfile && !IsAllowedForSwarmNode(command.Kind))
        {
            await WriteFailedAsync(
                command,
                sessionId,
                outgoing,
                "Command is not allowed for the swarm-node Agent profile.",
                cancellationToken);
            return;
        }

        try
        {
            switch (command.Kind)
            {
                case EdgeCommandKind.PlatformCheckHealth:
                    await HandlePlatformCheckHealthAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.PlatformGetInfo:
                    await HandlePlatformGetInfoAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.PlatformStatsStream:
                    await HandlePlatformStatsStreamAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.PlatformDaemonEventsStream:
                    await HandlePlatformDaemonEventsStreamAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.PlatformPrune:
                    await HandlePlatformPruneAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.ContainerList:
                    await HandleContainerListAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.ContainerLogsStream:
                    await HandleContainerLogsStreamAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.ContainerInspect:
                    await HandleContainerInspectAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.ContainerCreate:
                    await HandleContainerCreateAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.ContainerStart:
                    await HandleContainerPatchAsync(command, sessionId, outgoing, ContainerAction.START, cancellationToken);
                    break;
                case EdgeCommandKind.ContainerStop:
                    await HandleContainerPatchAsync(command, sessionId, outgoing, ContainerAction.STOP, cancellationToken);
                    break;
                case EdgeCommandKind.ContainerPause:
                    await HandleContainerPatchAsync(command, sessionId, outgoing, ContainerAction.PAUSE, cancellationToken);
                    break;
                case EdgeCommandKind.ContainerUnpause:
                    await HandleContainerPatchAsync(command, sessionId, outgoing, ContainerAction.UNPAUSE, cancellationToken);
                    break;
                case EdgeCommandKind.ContainerRestart:
                    await HandleContainerPatchAsync(command, sessionId, outgoing, ContainerAction.RESTART, cancellationToken);
                    break;
                case EdgeCommandKind.ContainerDelete:
                    await HandleContainerDeleteAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.ContainerStatsStream:
                    await HandleContainerStatsStreamAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.ContainersStatsStream:
                    await HandleContainersStatsStreamAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.ContainerExec:
                    await HandleContainerExecAsync(command, sessionId, outgoing, input, cancellationToken);
                    break;
                case EdgeCommandKind.ContainerExecBinary:
                    await HandleContainerExecBinaryAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.ImageGet:
                    await HandleImageGetAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.ImageList:
                    await HandleImageListAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.ImageInspect:
                    await HandleImageInspectAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.ImageDelete:
                    await HandleImageDeleteAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.ImageHistory:
                    await HandleImageHistoryAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.ImageExposedPorts:
                    await HandleImageExposedPortsAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.ImageDistributionInspect:
                    await HandleImageDistributionInspectAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.ImagePullStream:
                    await HandleImagePullStreamAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.ImageBuildStream:
                    await HandleImageBuildStreamAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.ImagePushStream:
                    await HandleImagePushStreamAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.ImageCheckBuildHost:
                    await HandleImageCheckBuildHostAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.VolumeList:
                    await HandleVolumeListAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.VolumeInspect:
                    await HandleVolumeInspectAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.VolumeCreate:
                    await HandleVolumeCreateAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.VolumeDelete:
                    await HandleVolumeDeleteAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.NetworkList:
                    await HandleNetworkListAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.NetworkInspect:
                    await HandleNetworkInspectAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.NetworkCreate:
                    await HandleNetworkCreateAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.NetworkDelete:
                    await HandleNetworkDeleteAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.StackApplyStream:
                    await HandleStackApplyStreamAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.DeploymentApply:
                    await HandleDeploymentApplyAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.SwarmNodeList:
                    await HandleSwarmNodeListAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.SwarmNodeInspect:
                    await HandleSwarmNodeInspectAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.SwarmNodeUpdate:
                    await HandleSwarmNodeUpdateAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.SwarmServiceList:
                    await HandleSwarmServiceListAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.SwarmServiceInspect:
                    await HandleSwarmServiceInspectAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.SwarmTaskList:
                    await HandleSwarmTaskListAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.SwarmTaskInspect:
                    await HandleSwarmTaskInspectAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.SwarmNetworkList:
                    await HandleSwarmNetworkListAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.SwarmNetworkInspect:
                    await HandleSwarmNetworkInspectAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.SwarmSecretList:
                    await HandleSwarmSecretListAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.SwarmSecretInspect:
                    await HandleSwarmSecretInspectAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.SwarmSecretCreate:
                    await HandleSwarmSecretCreateAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.SwarmSecretUpdate:
                    await HandleSwarmSecretUpdateAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.SwarmSecretDelete:
                    await HandleSwarmSecretDeleteAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.SwarmConfigList:
                    await HandleSwarmConfigListAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.SwarmConfigInspect:
                    await HandleSwarmConfigInspectAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.SwarmConfigData:
                    await HandleSwarmConfigDataAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.SwarmConfigCreate:
                    await HandleSwarmConfigCreateAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.SwarmConfigUpdate:
                    await HandleSwarmConfigUpdateAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.SwarmConfigDelete:
                    await HandleSwarmConfigDeleteAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.SwarmServiceLogs:
                    await HandleSwarmServiceLogsAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.SwarmTaskLogs:
                    await HandleSwarmTaskLogsAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.SwarmServiceCreate:
                    await HandleSwarmServiceCreateAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.SwarmServiceUpdate:
                    await HandleSwarmServiceUpdateAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.SwarmServiceDelete:
                    await HandleSwarmServiceDeleteAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.SwarmServiceRestart:
                    await HandleSwarmServiceRestartAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.SwarmSystemServiceCreate:
                    await HandleSwarmSystemServiceCreateAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                case EdgeCommandKind.SwarmSystemServiceUpdate:
                    await HandleSwarmSystemServiceUpdateAsync(command, sessionId, outgoing, cancellationToken);
                    break;
                default:
                    await WriteFailedAsync(command, sessionId, outgoing, $"Edge command '{command.Kind}' is not supported.", cancellationToken);
                    break;
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            await WriteFailedAsync(command, sessionId, outgoing, "Edge command was canceled.", CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Edge command {CommandId} failed", command.CommandId);
            await WriteFailedAsync(command, sessionId, outgoing, ex.Message, CancellationToken.None);
        }
    }

    private static bool IsAllowedForSwarmNode(EdgeCommandKind kind)
        => kind is
            EdgeCommandKind.PlatformCheckHealth or
            EdgeCommandKind.PlatformGetInfo or
            EdgeCommandKind.PlatformStatsStream or
            EdgeCommandKind.PlatformDaemonEventsStream or
            EdgeCommandKind.ContainerList or
            EdgeCommandKind.ContainerLogsStream or
            EdgeCommandKind.ContainerInspect or
            EdgeCommandKind.ContainerStart or
            EdgeCommandKind.ContainerStop or
            EdgeCommandKind.ContainerPause or
            EdgeCommandKind.ContainerUnpause or
            EdgeCommandKind.ContainerRestart or
            EdgeCommandKind.ContainerDelete or
            EdgeCommandKind.ContainerStatsStream or
            EdgeCommandKind.ContainersStatsStream or
            EdgeCommandKind.ContainerExec or
            EdgeCommandKind.ContainerCreate or
            EdgeCommandKind.ContainerExecBinary or
            EdgeCommandKind.ImageList or
            EdgeCommandKind.ImageInspect or
            EdgeCommandKind.VolumeList or
            EdgeCommandKind.VolumeInspect or
            EdgeCommandKind.VolumeCreate or
            EdgeCommandKind.VolumeDelete or
            EdgeCommandKind.NetworkList or
            EdgeCommandKind.NetworkInspect;

    private async Task HandlePlatformCheckHealthAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        _ = Google.Protobuf.WellKnownTypes.Empty.Parser.ParseFrom(command.Payload);
        var result = await platformService.HealthCheck(cancellationToken);
        await WriteResultAsync(command, sessionId, outgoing, result, value => value.Map(), cancellationToken);
    }

    private async Task HandlePlatformGetInfoAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        _ = Google.Protobuf.WellKnownTypes.Empty.Parser.ParseFrom(command.Payload);
        var result = await platformService.GetPlatformInfo(cancellationToken);
        await WriteResultAsync(command, sessionId, outgoing, result, value => value.Map(), cancellationToken);
    }

    private async Task HandlePlatformStatsStreamAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = PlatformStatsRequest.Parser.ParseFrom(command.Payload);
        await foreach (var platform in platformService.StreamPlatformStatsAsync(request.FetchIntervalMs, cancellationToken))
        {
            await WriteOutputAsync(command, sessionId, outgoing, platform.Map().ToByteArray(), cancellationToken);
        }

        await WriteCompletedAsync(command, sessionId, outgoing, cancellationToken);
    }

    private async Task HandlePlatformDaemonEventsStreamAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        _ = Google.Protobuf.WellKnownTypes.Empty.Parser.ParseFrom(command.Payload);
        await foreach (var daemonEvent in monitorEventsService.StreamEvents(cancellationToken))
        {
            if (daemonEvent is null
                || (options.IsSwarmNodeProfile
                    && daemonEvent.Scope != EventMessageScope.Local))
                continue;

            await WriteOutputAsync(command, sessionId, outgoing, daemonEvent.Map().ToByteArray(), cancellationToken);
        }

        await WriteCompletedAsync(command, sessionId, outgoing, cancellationToken);
    }

    private async Task HandlePlatformPruneAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = PruneRequest.Parser.ParseFrom(command.Payload);
        var result = await platformService.PruneAsync(request.Resource.Map(), cancellationToken);
        await WriteResultAsync(command, sessionId, outgoing, result, value => value.Map(), cancellationToken);
    }

    private async Task HandleContainerListAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = ListContainersRequest.Parser.ParseFrom(command.Payload);
        var filters = request.Filters.ToDictionary(
            filter => filter.Key,
            filter => (IDictionary<string, bool>)filter.Value.Options.ToDictionary(opt => opt.Key, opt => opt.Value));

        var result = await containerService.ListContainersAsync(
            new ListContainersCommand(request.All, request.Limit, request.Size, filters),
            cancellationToken);
        await WriteResultAsync(command, sessionId, outgoing, result, value => value.Map(), cancellationToken);
    }

    private async Task HandleContainerLogsStreamAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = ContainerLogRequest.Parser.ParseFrom(command.Payload);
        await foreach (var log in containerService.StreamLogsAsync(
                           request.ContainerId,
                           cancellationToken,
                           follow: !request.HasFollow || request.Follow,
                           tail: request.Tail > 0 ? request.Tail : 100))
        {
            var response = new ContainerLogResponse { Log = ByteString.CopyFrom(log.Span) };
            await WriteOutputAsync(command, sessionId, outgoing, response.ToByteArray(), cancellationToken);
        }

        await WriteCompletedAsync(command, sessionId, outgoing, cancellationToken);
    }

    private async Task HandleContainerInspectAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = InspectContainerRequest.Parser.ParseFrom(command.Payload);
        var result = await containerService.InspectAsync(request.ContainerId, cancellationToken);
        await WriteResultAsync(command, sessionId, outgoing, result, value => value.Map(), cancellationToken);
    }

    private async Task HandleContainerCreateAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = CreateContainerRequest.Parser.ParseFrom(command.Payload);
        if (options.IsSwarmNodeProfile
            && !IsAllowedVolumeHelper(request)
            && !IsAllowedBackupHelper(request))
        {
            await WriteFailedAsync(
                command,
                sessionId,
                outgoing,
                "Only a constrained Citadel helper can be created by the swarm-node Agent profile.",
                cancellationToken);
            return;
        }

        Dictionary<string, EndpointSettings>? networks = [];
        foreach (var (key, value) in request.Networks ?? [])
        {
            networks[key] = value.Map();
        }

        var result = await containerService.CreateAsync(
            new CreateContainersCommand(
                ImageId: request.ImageId,
                Name: request.Name,
                WorkingDir: request.WorkingDir,
                User: request.User,
                MemoryLimit: request.MemoryLimit,
                CpuQuota: request.CpuQuota,
                MemoryReservation: request.MemoryReservation,
                MemorySwap: request.MemorySwap,
                PidsLimit: request.PidsLimit,
                AutoRemove: request.AutoRemove,
                Privileged: request.Privileged,
                ReadonlyRootfs: request.ReadonlyRootfs,
                RestartPolicy: request.RestartPolicy.Map(),
                Labels: request.Labels?.ToDictionary(),
                EnvVars: request.EnvVars?.ToList(),
                Ports: request.Ports?.ToList(),
                Volumes: request.Volumes?.ToList(),
                Mounts: request.Mounts?.Select(mount => mount.MapToCreateMount()).ToList(),
                CapAdd: request.CapAdd?.ToList(),
                CapDrop: request.CapDrop?.ToList(),
                SecurityOpt: request.SecurityOpt?.ToList(),
                NetworkMode: request.NetworkMode,
                Networks: networks,
                EntryPoint: request.EntryPoint?.ToList(),
                Command: request.Command?.ToList()),
            cancellationToken);
        await WriteResultAsync(command, sessionId, outgoing, result, value => new CreateContainerResponse { ContainerId = value }, cancellationToken);
    }

    private async Task HandleContainerPatchAsync(
        EdgeCommand command,
        string sessionId,
        ChannelWriter<AgentEnvelope> outgoing,
        ContainerAction action,
        CancellationToken cancellationToken)
    {
        var request = ContainerIds.Parser.ParseFrom(command.Payload);
        var result = await containerService.PatchAsync(new PatchContainersCommand([.. request.Ids], action), cancellationToken);
        await WriteResultAsync(command, sessionId, outgoing, result, cancellationToken);
    }

    private async Task HandleContainerDeleteAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = DeleteContainerRequest.Parser.ParseFrom(command.Payload);
        var result = await containerService.DeleteAsync(new DeleteContainersCommand([.. request.Ids], request.V, request.Force, request.Link), cancellationToken);
        await WriteResultAsync(command, sessionId, outgoing, result, cancellationToken);
    }

    private async Task HandleContainerStatsStreamAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = StreamContainerStatsRequest.Parser.ParseFrom(command.Payload);
        await foreach (var container in containerService.StreamContainerStatsAsync(request.ContainerId, request.FetchIntervalMs, cancellationToken))
        {
            await WriteOutputAsync(command, sessionId, outgoing, container.Map().ToByteArray(), cancellationToken);
        }

        await WriteCompletedAsync(command, sessionId, outgoing, cancellationToken);
    }

    private async Task HandleContainersStatsStreamAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = StreamContainersStatsRequest.Parser.ParseFrom(command.Payload);
        await foreach (var containers in containerService.StreamContainersStatsAsync(request.FetchIntervalMs, cancellationToken))
        {
            await WriteOutputAsync(command, sessionId, outgoing, containers.Map().ToByteArray(), cancellationToken);
        }

        await WriteCompletedAsync(command, sessionId, outgoing, cancellationToken);
    }

    private async Task HandleContainerExecAsync(
        EdgeCommand command,
        string sessionId,
        ChannelWriter<AgentEnvelope> outgoing,
        ChannelReader<StreamInput> input,
        CancellationToken cancellationToken)
    {
        var openMessage = ExecClientMessage.Parser.ParseFrom(command.Payload);
        if (openMessage.Open is not { } open ||
            string.IsNullOrWhiteSpace(open.ContainerId) ||
            open.Cmd.Count == 0)
        {
            await WriteFailedAsync(command, sessionId, outgoing, "container_id and cmd are required", cancellationToken);
            return;
        }

        var sessionResult = await containerService.ExecAsync(open.ContainerId, [.. open.Cmd], cancellationToken);
        if (!sessionResult.IsSuccess(out var session, out var error))
        {
            await WriteFailedAsync(command, sessionId, outgoing, error?.Message ?? "Failed to start exec session.", cancellationToken);
            return;
        }

        await using (session)
        using (var execCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
        {
            var outputTask = PumpExecOutputAsync(command, sessionId, outgoing, session, execCts.Token);
            var inputTask = PumpExecInputAsync(session, input, execCts.Token);

            await Task.WhenAny(outputTask, inputTask);
            await execCts.CancelAsync();
            await SuppressCancellationAsync(outputTask);
            await SuppressCancellationAsync(inputTask);
        }

        await WriteCompletedAsync(command, sessionId, outgoing, CancellationToken.None);
    }

    private async Task HandleContainerExecBinaryAsync(
        EdgeCommand command,
        string sessionId,
        ChannelWriter<AgentEnvelope> outgoing,
        CancellationToken cancellationToken)
    {
        var request = ExecBinaryRequest.Parser.ParseFrom(command.Payload);
        if (string.IsNullOrWhiteSpace(request.ContainerId) || request.Cmd.Count == 0)
        {
            await WriteFailedAsync(command, sessionId, outgoing, "container_id and cmd are required", cancellationToken);
            return;
        }

        if (options.IsSwarmNodeProfile)
        {
            var inspection = await containerService.InspectAsync(request.ContainerId, cancellationToken);
            var labels = inspection.IsSuccess(out var container)
                ? container.Config?.Labels
                : null;
            var volumeHelper = HasLabel(labels, "citadel.volume-browser")
                               && IsAllowedVolumeHelperExec(request);
            var backupHelper = HasLabel(labels, "citadel.backup-helper")
                               && HasPlatformOwnership(labels)
                               && IsAllowedBackupHelperExec(request);
            if (!volumeHelper && !backupHelper)
            {
                await WriteFailedAsync(
                    command,
                    sessionId,
                    outgoing,
                    "Binary exec is restricted to constrained Citadel helper containers on the swarm-node Agent profile.",
                    cancellationToken);
                return;
            }
        }

        var result = await containerService.ExecBinaryAsync(
            new BinaryExecCommand(
                request.ContainerId,
                [.. request.Cmd],
                request.Env.Count == 0 ? null : request.Env.ToDictionary(kvp => kvp.Key, kvp => kvp.Value),
                request.AttachStdout ?? true,
                request.AttachStderr ?? true,
                request.Tty),
            cancellationToken);

        if (!result.IsSuccess(out var session, out var error))
        {
            await WriteFailedAsync(command, sessionId, outgoing, error?.Message ?? "Failed to start binary exec session.", cancellationToken);
            return;
        }

        await using (session.ConfigureAwait(false))
        {
            try
            {
                await foreach (var chunk in session.Output.WithCancellation(cancellationToken))
                {
                    await WriteOutputAsync(command, sessionId, outgoing, new ExecServerMessage
                    {
                        Output = new ExecOutput
                        {
                            Data = ByteString.CopyFrom(chunk.Data.Span),
                            Stream = chunk.Stream == BinaryExecStream.Stderr ? StreamType.Stderr : StreamType.Stdout
                        }
                    }.ToByteArray(), cancellationToken);
                }

                var exitCode = await session.GetExitCodeAsync(cancellationToken);
                await WriteOutputAsync(command, sessionId, outgoing, new ExecServerMessage
                {
                    Exit = new ExecExit { ExitCode = exitCode ?? -1 }
                }.ToByteArray(), cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Edge binary exec command {CommandId} failed", command.CommandId);
                await WriteOutputAsync(command, sessionId, outgoing, new ExecServerMessage
                {
                    Error = new ExecError { Message = ex.Message }
                }.ToByteArray(), CancellationToken.None);
            }
        }

        await WriteCompletedAsync(command, sessionId, outgoing, CancellationToken.None);
    }

    private static bool IsAllowedVolumeHelper(CreateContainerRequest request)
    {
        if (!request.Labels.TryGetValue("citadel.volume-browser", out var browserLabel)
            || !string.Equals(browserLabel, "true", StringComparison.OrdinalIgnoreCase)
            || string.IsNullOrWhiteSpace(request.Name)
            || !request.Name.StartsWith("citadel-volume-helper-", StringComparison.Ordinal)
            || request.Privileged == true
            || request.ReadonlyRootfs != true
            || !string.Equals(request.User, "0", StringComparison.Ordinal)
            || !string.Equals(request.NetworkMode, "none", StringComparison.Ordinal)
            || request.EnvVars.Count != 0
            || request.Ports.Count != 0
            || request.Volumes.Count != 0
            || request.Networks.Count != 0
            || request.Mounts.Count != 1
            || request.EntryPoint.Count != 1
            || !string.Equals(request.EntryPoint[0], "/app/Citadel.Agent.VolumeHelper", StringComparison.Ordinal)
            || request.Command.Count != 2
            || !string.Equals(request.Command[0], "volume-helper", StringComparison.Ordinal)
            || !string.Equals(request.Command[1], "idle", StringComparison.Ordinal)
            || request.CapAdd.Count != 1
            || !string.Equals(request.CapAdd[0], "DAC_READ_SEARCH", StringComparison.Ordinal)
            || request.CapDrop.Count != 1
            || !string.Equals(request.CapDrop[0], "ALL", StringComparison.Ordinal)
            || request.SecurityOpt.Count != 1
            || !string.Equals(request.SecurityOpt[0], "no-new-privileges", StringComparison.Ordinal))
        {
            return false;
        }

        var mounts = request.Mounts.Select(static mount => mount.MapToCreateMount()).ToArray();
        var data = mounts.SingleOrDefault(static mount => string.Equals(mount.Target, "/data", StringComparison.Ordinal));
        if (data is null
            || data.Type != ContainerMountType.Volume
            || !data.ReadOnly
            || string.IsNullOrWhiteSpace(data.Source))
        {
            return false;
        }

        return true;
    }

    private bool IsAllowedBackupHelper(CreateContainerRequest request)
    {
        if (!HasLabel(request.Labels, "citadel.backup-helper")
            || !HasPlatformOwnership(request.Labels)
            || string.IsNullOrWhiteSpace(request.Name)
            || !request.Name.StartsWith("citadel-backup-helper-", StringComparison.Ordinal)
            || !string.Equals(request.WorkingDir, "/tmp", StringComparison.Ordinal)
            || !string.Equals(request.User, "0", StringComparison.Ordinal)
            || request.MemoryLimit != 512L * 1024 * 1024
            || request.MemorySwap != 512L * 1024 * 1024
            || request.PidsLimit != 128
            || request.AutoRemove != true
            || request.Privileged == true
            || request.ReadonlyRootfs == true
            || !string.IsNullOrWhiteSpace(request.NetworkMode)
            || request.EnvVars.Count != 0
            || request.Ports.Count != 0
            || request.Volumes.Count != 0
            || request.Networks.Count != 0
            || request.Mounts.Count != 1
            || request.EntryPoint.Count != 1
            || !string.Equals(request.EntryPoint[0], "/bin/sh", StringComparison.Ordinal)
            || request.Command.Count != 2
            || !string.Equals(request.Command[0], "-c", StringComparison.Ordinal)
            || !IsBoundedHelperLifetime(request.Command[1])
            || request.CapAdd.Count != 2
            || !request.CapAdd.Contains("DAC_READ_SEARCH")
            || !request.CapAdd.Contains("FOWNER")
            || request.CapDrop.Count != 1
            || !string.Equals(request.CapDrop[0], "ALL", StringComparison.Ordinal)
            || request.SecurityOpt.Count != 1
            || !string.Equals(request.SecurityOpt[0], "no-new-privileges", StringComparison.Ordinal))
        {
            return false;
        }

        var mount = request.Mounts[0].MapToCreateMount();
        return mount.Type == ContainerMountType.Volume
               && !string.IsNullOrWhiteSpace(mount.Source)
               && ((string.Equals(mount.Target, "/source", StringComparison.Ordinal) && mount.ReadOnly)
                   || (string.Equals(mount.Target, "/target", StringComparison.Ordinal) && !mount.ReadOnly));
    }

    private bool HasPlatformOwnership(IDictionary<string, string>? labels)
        => labels is not null
           && !string.IsNullOrWhiteSpace(options.PlatformId)
           && labels.TryGetValue("citadel.platform-id", out var platformId)
           && string.Equals(platformId, options.PlatformId, StringComparison.OrdinalIgnoreCase);

    private static bool HasLabel(IDictionary<string, string>? labels, string name)
        => labels is not null
           && labels.TryGetValue(name, out var value)
           && string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);

    private static bool IsBoundedHelperLifetime(string command)
    {
        const string prefix = "trap 'exit 0' TERM INT; sleep ";
        return command.StartsWith(prefix, StringComparison.Ordinal)
               && long.TryParse(command.AsSpan(prefix.Length), out var seconds)
               && seconds is >= 300 and <= 86_700;
    }

    private static bool IsAllowedVolumeHelperExec(ExecBinaryRequest request)
    {
        if (request.Env.Count != 0
            || request.Tty == true
            || request.Cmd.Count < 7
            || !string.Equals(request.Cmd[0], "/app/Citadel.Agent.VolumeHelper", StringComparison.Ordinal)
            || !string.Equals(request.Cmd[1], "volume-helper", StringComparison.Ordinal)
            || !string.Equals(request.Cmd[3], "--root", StringComparison.Ordinal)
            || !string.Equals(request.Cmd[4], "/data", StringComparison.Ordinal)
            || !string.Equals(request.Cmd[5], "--path", StringComparison.Ordinal)
            || string.IsNullOrWhiteSpace(request.Cmd[6]))
        {
            return false;
        }

        return request.Cmd[2] switch
        {
            "inspect" or "stream-directory" or "stream-file" => request.Cmd.Count == 7,
            "list" => request.Cmd.Count == 11
                      && string.Equals(request.Cmd[7], "--max-entries", StringComparison.Ordinal)
                      && string.Equals(request.Cmd[8], "1000", StringComparison.Ordinal)
                      && string.Equals(request.Cmd[9], "--max-payload-bytes", StringComparison.Ordinal)
                      && string.Equals(request.Cmd[10], "1048576", StringComparison.Ordinal),
            _ => false
        };
    }

    private static bool IsAllowedBackupHelperExec(ExecBinaryRequest request)
    {
        if (request.Tty == true
            || request.Cmd.Count < 2
            || request.Cmd.Count > 256
            || !string.Equals(request.Cmd[0], "restic", StringComparison.Ordinal)
            || !request.Env.ContainsKey("RESTIC_REPOSITORY")
            || !request.Env.ContainsKey("RESTIC_PASSWORD")
            || !request.Env.ContainsKey("AWS_ACCESS_KEY_ID")
            || !request.Env.ContainsKey("AWS_SECRET_ACCESS_KEY")
            || request.Env.Keys.Any(static key => key is not (
                "RESTIC_REPOSITORY" or
                "RESTIC_PASSWORD" or
                "AWS_ACCESS_KEY_ID" or
                "AWS_SECRET_ACCESS_KEY" or
                "AWS_SESSION_TOKEN" or
                "AWS_DEFAULT_REGION")))
        {
            return false;
        }

        var argumentIndex = 1;
        while (argumentIndex < request.Cmd.Count
               && string.Equals(request.Cmd[argumentIndex], "-o", StringComparison.Ordinal))
        {
            if (++argumentIndex >= request.Cmd.Count
                || !request.Cmd[argumentIndex].StartsWith("s3.bucket-lookup=", StringComparison.Ordinal))
            {
                return false;
            }

            argumentIndex++;
        }

        if (argumentIndex >= request.Cmd.Count)
            return false;

        return request.Cmd[argumentIndex] switch
        {
            "backup" => request.Cmd.Contains("/source"),
            "restore" => request.Cmd.Contains("/target"),
            _ => false
        };
    }

    private async Task HandleImageGetAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = GetImageRequest.Parser.ParseFrom(command.Payload);
        var result = await imageService.GetAsync(request.Id, cancellationToken);
        await WriteResultAsync(command, sessionId, outgoing, result, value => ImageMappers.Map(value), cancellationToken);
    }

    private async Task HandleImageListAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        _ = ListImagesRequest.Parser.ParseFrom(command.Payload);
        var result = await imageService.ListAsync(cancellationToken);
        await WriteResultAsync(command, sessionId, outgoing, result, value => ImageMappers.Map(value), cancellationToken);
    }

    private async Task HandleImageInspectAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = InspectImageRequest.Parser.ParseFrom(command.Payload);
        var result = await imageService.InspectAsync(request.Id, cancellationToken);
        await WriteResultAsync(command, sessionId, outgoing, result, value => value.Map(), cancellationToken);
    }

    private async Task HandleImageDeleteAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = DeleteImageRequest.Parser.ParseFrom(command.Payload);
        var result = await imageService.DeleteAsync(new DeleteImageCommand([.. request.Ids], request.Force, request.Noprune), cancellationToken);
        await WriteResultAsync(command, sessionId, outgoing, result, value => value.Map(), cancellationToken);
    }

    private async Task HandleImageHistoryAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = HistoryImageRequest.Parser.ParseFrom(command.Payload);
        var result = await imageService.HistoryAsync(request.Id, cancellationToken);
        await WriteResultAsync(command, sessionId, outgoing, result, value => value.Map(), cancellationToken);
    }

    private async Task HandleImageExposedPortsAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = GetExposedPortsRequest.Parser.ParseFrom(command.Payload);
        var result = await imageService.GetExposedPortsAsync(request.Id, cancellationToken);
        await WriteResultAsync(command, sessionId, outgoing, result, value => value.Map(), cancellationToken);
    }

    private async Task HandleImageDistributionInspectAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = DistributionInspectRequest.Parser.ParseFrom(command.Payload);
        var result = await imageService.DistributionInspectAsync(request.ImageName, request.Auth, cancellationToken);
        await WriteResultAsync(command, sessionId, outgoing, result, value => value.Map(), cancellationToken);
    }

    private async Task HandleImagePullStreamAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = PullImageRequest.Parser.ParseFrom(command.Payload);
        var pullCommand = new PullImageStreamCommand(request.FromImage, request.FromSrc, request.Repo, request.Auth, request.Tag, request.Changes ?? []);
        await foreach (var item in imageService.StreamPullImage(pullCommand, cancellationToken))
        {
            await WriteOutputAsync(command, sessionId, outgoing, item.Map().ToByteArray(), cancellationToken);
        }

        await WriteCompletedAsync(command, sessionId, outgoing, cancellationToken);
    }

    private async Task HandleImageBuildStreamAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = BuildImageRequest.Parser.ParseFrom(command.Payload);
        var buildCommand = new BuildImageStreamCommand(
            request.ContextDirectory,
            request.DockerfilePath,
            [.. request.Tags],
            request.BuildArgs.ToDictionary(kvp => kvp.Key, kvp => kvp.Value),
            request.Target,
            request.RegistryAuth,
            request.RegistryHost,
            TimeSpan.FromSeconds(Math.Max(1, request.TimeoutSeconds)),
            request.MaxLineBytes > 0 ? request.MaxLineBytes : 16_384,
            request.ContextArchive.Length > 0 ? request.ContextArchive.ToByteArray() : null,
            request.DockerfileArchivePath,
            [.. request.BuildSecrets.Select(static secret => new Hosting.DockerClient.Models.Images.BuildImageSecret(secret.Id, secret.Value))]);

        await foreach (var item in imageService.StreamBuildImage(buildCommand, cancellationToken))
        {
            await WriteOutputAsync(command, sessionId, outgoing, item.MapBuild().ToByteArray(), cancellationToken);
        }

        await WriteCompletedAsync(command, sessionId, outgoing, cancellationToken);
    }

    private async Task HandleImagePushStreamAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = PushImageRequest.Parser.ParseFrom(command.Payload);
        await foreach (var item in imageService.StreamPushImage(new PushImageStreamCommand(request.ImageReference, request.RegistryAuth), cancellationToken))
        {
            await WriteOutputAsync(command, sessionId, outgoing, item.MapBuild().ToByteArray(), cancellationToken);
        }

        await WriteCompletedAsync(command, sessionId, outgoing, cancellationToken);
    }

    private async Task HandleImageCheckBuildHostAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var result = await imageService.CheckBuildHostAsync(cancellationToken);
        await WriteResultAsync(command, sessionId, outgoing, result, value => value.Map(), cancellationToken);
    }

    private async Task HandleVolumeListAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = ListVolumesRequest.Parser.ParseFrom(command.Payload);
        var result = await volumeService.ListAsync(new ListVolumesCommand(request.Dangling, request.Driver, request.Name), cancellationToken);
        await WriteResultAsync(command, sessionId, outgoing, result, value => value.Map(), cancellationToken);
    }

    private async Task HandleVolumeInspectAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = InspectVolumeRequest.Parser.ParseFrom(command.Payload);
        var result = await volumeService.InspectAsync(request.Name, cancellationToken);
        await WriteResultAsync(command, sessionId, outgoing, result, value => value.Map(), cancellationToken);
    }

    private async Task HandleVolumeCreateAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = CreateVolumeRequest.Parser.ParseFrom(command.Payload);
        if (options.IsSwarmNodeProfile && !IsAllowedBackupRestoreVolumeCreate(request))
        {
            await WriteFailedAsync(
                command,
                sessionId,
                outgoing,
                "Only a Citadel-owned backup restore Volume can be created by the swarm-node Agent profile.",
                cancellationToken);
            return;
        }

        var result = await volumeService.CreateAsync(new CreateVolumeCommand(request.Name, request.Driver, request.Options, request.Labels), cancellationToken);
        await WriteResultAsync(command, sessionId, outgoing, result, value => value.Map(), cancellationToken);
    }

    private async Task HandleVolumeDeleteAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = RemoveVolumeRequest.Parser.ParseFrom(command.Payload);
        if (options.IsSwarmNodeProfile)
        {
            if (request.Force || request.Names.Count != 1)
            {
                await WriteFailedAsync(
                    command,
                    sessionId,
                    outgoing,
                    "Only one unused Citadel-owned backup restore Volume can be deleted by the swarm-node Agent profile.",
                    cancellationToken);
                return;
            }

            var inspection = await volumeService.InspectAsync(request.Names[0], cancellationToken);
            if (!inspection.IsSuccess(out var volume)
                || !IsOwnedBackupRestoreVolume(volume.Labels)
                || !string.Equals(volume.Driver, "local", StringComparison.Ordinal)
                || volume.Options.Count != 0
                || volume.InUse
                || volume.Containers?.Any() == true)
            {
                await WriteFailedAsync(
                    command,
                    sessionId,
                    outgoing,
                    "Only one unused Citadel-owned backup restore Volume can be deleted by the swarm-node Agent profile.",
                    cancellationToken);
                return;
            }
        }

        var result = await volumeService.DeleteAsync(new DeleteVolumeCommand([.. request.Names], request.Force), cancellationToken);
        await WriteResultWithoutPayloadAsync(command, sessionId, outgoing, result, cancellationToken);
    }

    private bool IsAllowedBackupRestoreVolumeCreate(CreateVolumeRequest request)
        => !string.IsNullOrWhiteSpace(request.Name)
           && string.Equals(request.Driver, "local", StringComparison.Ordinal)
           && request.Options.Count == 0
           && request.Labels.Count == 2
           && IsOwnedBackupRestoreVolume(request.Labels);

    private bool IsOwnedBackupRestoreVolume(IDictionary<string, string>? labels)
        => HasPlatformOwnership(labels)
           && labels is not null
           && labels.TryGetValue("citadel.backup.restoreRunId", out var restoreRunId)
           && Guid.TryParse(restoreRunId, out _);

    private async Task HandleNetworkListAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = ListNetworksRequest.Parser.ParseFrom(command.Payload);
        var result = await networkService.ListAsync(new Hosting.DockerClient.Models.Networks.ListNetworksCommand(
            Id: request.Id,
            Dangling: request.Dangling,
            Driver: request.Driver,
            Name: request.Name), cancellationToken);
        await WriteResultAsync(command, sessionId, outgoing, result, value => value.Map(), cancellationToken);
    }

    private async Task HandleNetworkInspectAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = InspectNetworkRequest.Parser.ParseFrom(command.Payload);
        var result = await networkService.InspectAsync(request.Id, cancellationToken);
        await WriteResultAsync(command, sessionId, outgoing, result, value => value.Map(), cancellationToken);
    }

    private async Task HandleNetworkCreateAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = CreateNetworkRequest.Parser.ParseFrom(command.Payload);
        var createCommand = new CreateNetworkCommand(
            Name: request.Name,
            Driver: request.Driver,
            Scope: request.Scope,
            Internal: request.Internal,
            Attachable: request.Attachable,
            Ingress: request.Ingress,
            EnableIPv6: request.EnableIPv6,
            EnableIPv4: request.EnableIPv4,
            ConfigOnly: request.ConfigOnly,
            ConfigFrom: !string.IsNullOrEmpty(request.ConfigFrom?.Network) ? new ConfigFrom(request.ConfigFrom.Network) : null,
            Ipam: request.Ipam is null
                ? null
                : new IPAM
                {
                    Driver = request.Ipam.Driver,
                    Options = request.Ipam.Options.ToDictionary(),
                    Config = [.. request.Ipam.Config.Select(config => new IPAMConfig { Gateway = config.Gateway, IPRange = config.IpRange, Subnet = config.Subnet })]
                },
            Options: request.Options.ToDictionary(),
            Labels: request.Labels.ToDictionary());

        var result = await networkService.CreateAsync(createCommand, cancellationToken);
        await WriteResultAsync(command, sessionId, outgoing, result, value => value.Map(), cancellationToken);
    }

    private async Task HandleNetworkDeleteAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = DeleteNetworkRequest.Parser.ParseFrom(command.Payload);
        var result = await networkService.DeleteAsync(new DeleteNetworkCommand(request.Ids), cancellationToken);
        await WriteResultWithoutPayloadAsync(command, sessionId, outgoing, result, cancellationToken);
    }

    private async Task HandleStackApplyStreamAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = StackApplyRequest.Parser.ParseFrom(command.Payload);
        await foreach (var result in stackService.ApplyStreamAsync(request.Map(), cancellationToken))
        {
            await WriteOutputAsync(command, sessionId, outgoing, result.Map().ToByteArray(), cancellationToken);
        }

        await WriteCompletedAsync(command, sessionId, outgoing, cancellationToken);
    }

    private async Task HandleDeploymentApplyAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = ApplyDeploymentRequest.Parser.ParseFrom(command.Payload);
        var deploymentCommand = new ApplyDeploymentSpec(
            ImageId: request.ImageId,
            Name: request.Name,
            RestartPolicy: request.Spec?.LifeCycleSpec?.RestartPolicy.Map(),
            MemoryLimit: (long?)request.Spec?.ResourceSpec?.MemoryLimit,
            NanoCpus: (long?)request.Spec?.ResourceSpec?.NanoCpus,
            StopTimeout: request.Spec?.LifeCycleSpec?.StopTimeout,
            StopSignal: request.Spec?.LifeCycleSpec?.StopSignal.Map(),
            Labels: request.Spec?.Labels?.ToDictionary(kvp => kvp.Key, kvp => kvp.Value),
            Ports: request.Spec?.Ports?.ToList(),
            EnvVars: request.Spec?.EnvVars?.ToList(),
            Volumes: request.Spec?.Volumes?.ToList(),
            Networks: request.Spec?.Networks?.ToList(),
            Command: request.Spec?.Command?.ToList());

        var result = await deploymentService.ApplyDeploymentAsync(deploymentCommand, cancellationToken);
        await WriteResultAsync(command, sessionId, outgoing, result, value => value.Map(), cancellationToken);
    }

    private async Task HandleSwarmNodeListAsync(
        EdgeCommand command,
        string sessionId,
        ChannelWriter<AgentEnvelope> outgoing,
        CancellationToken cancellationToken)
    {
        var request = ListSwarmNodesRequest.Parser.ParseFrom(command.Payload);
        var result = await swarmService.ListNodesAsync(
            request.MaxItems,
            request.IncludeTaskCounts,
            cancellationToken);
        await WriteResultAsync(command, sessionId, outgoing, result, SwarmMappers.Map, cancellationToken);
    }

    private async Task HandleSwarmNodeInspectAsync(
        EdgeCommand command,
        string sessionId,
        ChannelWriter<AgentEnvelope> outgoing,
        CancellationToken cancellationToken)
    {
        var request = InspectSwarmNodeRequest.Parser.ParseFrom(command.Payload);
        var result = await swarmService.InspectNodeAsync(request.NodeId, cancellationToken);
        await WriteResultAsync(command, sessionId, outgoing, result, SwarmMappers.Map, cancellationToken);
    }

    private async Task HandleSwarmNodeUpdateAsync(
        EdgeCommand command,
        string sessionId,
        ChannelWriter<AgentEnvelope> outgoing,
        CancellationToken cancellationToken)
    {
        var request = UpdateSwarmNodeRequest.Parser.ParseFrom(command.Payload);
        var result = await swarmService.UpdateNodeAsync(
            new UpdateSwarmNodeCommand(
                request.NodeId,
                checked((long)request.VersionIndex),
                request.Availability,
                request.Labels.ToDictionary()),
            cancellationToken);
        await WriteResultAsync(command, sessionId, outgoing, result, cancellationToken);
    }

    private async Task HandleSwarmServiceListAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = ListSwarmServicesRequest.Parser.ParseFrom(command.Payload);
        await WriteResultAsync(command, sessionId, outgoing, await swarmService.ListServicesAsync(request.MaxItems, cancellationToken), SwarmMappers.Map, cancellationToken);
    }
    private async Task HandleSwarmServiceInspectAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = InspectSwarmServiceRequest.Parser.ParseFrom(command.Payload);
        await WriteResultAsync(command, sessionId, outgoing, await swarmService.InspectServiceAsync(request.ServiceId, cancellationToken), SwarmMappers.Map, cancellationToken);
    }
    private async Task HandleSwarmServiceCreateAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = CreateManagedSwarmServiceRequest.Parser.ParseFrom(command.Payload);
        await WriteResultAsync(command, sessionId, outgoing, await swarmService.CreateServiceAsync(request.Map(), cancellationToken), SwarmMappers.Map, cancellationToken);
    }
    private async Task HandleSwarmServiceUpdateAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = UpdateManagedSwarmServiceRequest.Parser.ParseFrom(command.Payload);
        await WriteResultAsync(command, sessionId, outgoing, await swarmService.UpdateServiceAsync(request.Map(), cancellationToken), SwarmMappers.Map, cancellationToken);
    }
    private async Task HandleSwarmServiceDeleteAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = DeleteManagedSwarmServiceRequest.Parser.ParseFrom(command.Payload);
        await WriteResultAsync(command, sessionId, outgoing, await swarmService.DeleteServiceAsync(request.Map(), cancellationToken), cancellationToken);
    }
    private async Task HandleSwarmServiceRestartAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = RestartSwarmServiceRequest.Parser.ParseFrom(command.Payload);
        await WriteResultAsync(command, sessionId, outgoing, await swarmService.RestartServiceAsync(request.ServiceId, cancellationToken), cancellationToken);
    }
    private async Task HandleSwarmTaskListAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = ListSwarmTasksRequest.Parser.ParseFrom(command.Payload);
        await WriteResultAsync(command, sessionId, outgoing, await swarmService.ListTasksAsync(request.MaxItems, cancellationToken), SwarmMappers.Map, cancellationToken);
    }
    private async Task HandleSwarmTaskInspectAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = InspectSwarmTaskRequest.Parser.ParseFrom(command.Payload);
        await WriteResultAsync(command, sessionId, outgoing, await swarmService.InspectTaskAsync(request.TaskId, cancellationToken), SwarmMappers.Map, cancellationToken);
    }
    private async Task HandleSwarmNetworkListAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = ListSwarmNetworksRequest.Parser.ParseFrom(command.Payload);
        await WriteResultAsync(command, sessionId, outgoing, await swarmService.ListNetworksAsync(request.MaxItems, cancellationToken), SwarmMappers.Map, cancellationToken);
    }
    private async Task HandleSwarmNetworkInspectAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = InspectSwarmNetworkRequest.Parser.ParseFrom(command.Payload);
        await WriteResultAsync(command, sessionId, outgoing, await swarmService.InspectNetworkAsync(request.NetworkId, cancellationToken), SwarmMappers.Map, cancellationToken);
    }
    private async Task HandleSwarmSecretListAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = ListSwarmSecretsRequest.Parser.ParseFrom(command.Payload);
        await WriteResultAsync(command, sessionId, outgoing, await swarmService.ListSecretsAsync(request.MaxItems, cancellationToken), SwarmMappers.Map, cancellationToken);
    }
    private async Task HandleSwarmSecretInspectAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = InspectSwarmSecretRequest.Parser.ParseFrom(command.Payload);
        await WriteResultAsync(command, sessionId, outgoing, await swarmService.InspectSecretAsync(request.SecretId, cancellationToken), SwarmMappers.Map, cancellationToken);
    }
    private async Task HandleSwarmSecretCreateAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = CreateSwarmSecretRequest.Parser.ParseFrom(command.Payload);
        var mutation = new CreateSwarmSecretCommand(request.Name, request.Data.ToByteArray(), request.Labels.ToDictionary());
        await WriteResultAsync(
            command,
            sessionId,
            outgoing,
            await swarmService.CreateSecretAsync(mutation, cancellationToken),
            static value => new Citadel.Swarm.V1.SwarmResourceCreateResponse { ResourceId = value.ResourceId },
            cancellationToken);
    }
    private async Task HandleSwarmSecretUpdateAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = UpdateSwarmResourceLabelsRequest.Parser.ParseFrom(command.Payload);
        var mutation = new UpdateSwarmSecretLabelsCommand(request.ResourceId, checked((long)request.VersionIndex), request.Labels.ToDictionary());
        await WriteResultAsync(command, sessionId, outgoing, await swarmService.UpdateSecretLabelsAsync(mutation, cancellationToken), cancellationToken);
    }
    private async Task HandleSwarmSecretDeleteAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = DeleteSwarmSecretRequest.Parser.ParseFrom(command.Payload);
        await WriteResultAsync(command, sessionId, outgoing, await swarmService.DeleteSecretAsync(request.SecretId, cancellationToken), cancellationToken);
    }
    private async Task HandleSwarmConfigListAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = ListSwarmConfigsRequest.Parser.ParseFrom(command.Payload);
        await WriteResultAsync(command, sessionId, outgoing, await swarmService.ListConfigsAsync(request.MaxItems, cancellationToken), SwarmMappers.Map, cancellationToken);
    }
    private async Task HandleSwarmConfigInspectAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = InspectSwarmConfigRequest.Parser.ParseFrom(command.Payload);
        await WriteResultAsync(command, sessionId, outgoing, await swarmService.InspectConfigAsync(request.ConfigId, cancellationToken), SwarmMappers.Map, cancellationToken);
    }
    private async Task HandleSwarmConfigDataAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = InspectSwarmConfigRequest.Parser.ParseFrom(command.Payload);
        await WriteResultAsync(
            command,
            sessionId,
            outgoing,
            await swarmService.GetConfigDataAsync(request.ConfigId, cancellationToken),
            static data => new SwarmConfigDataResponse { Data = Google.Protobuf.ByteString.CopyFrom(data) },
            cancellationToken);
    }
    private async Task HandleSwarmConfigCreateAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = CreateSwarmConfigRequest.Parser.ParseFrom(command.Payload);
        var mutation = new CreateSwarmConfigCommand(request.Name, request.Data.ToByteArray(), request.Labels.ToDictionary());
        await WriteResultAsync(
            command,
            sessionId,
            outgoing,
            await swarmService.CreateConfigAsync(mutation, cancellationToken),
            static value => new Citadel.Swarm.V1.SwarmResourceCreateResponse { ResourceId = value.ResourceId },
            cancellationToken);
    }
    private async Task HandleSwarmConfigUpdateAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = UpdateSwarmResourceLabelsRequest.Parser.ParseFrom(command.Payload);
        var mutation = new UpdateSwarmConfigLabelsCommand(request.ResourceId, checked((long)request.VersionIndex), request.Labels.ToDictionary());
        await WriteResultAsync(command, sessionId, outgoing, await swarmService.UpdateConfigLabelsAsync(mutation, cancellationToken), cancellationToken);
    }
    private async Task HandleSwarmConfigDeleteAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = DeleteSwarmConfigRequest.Parser.ParseFrom(command.Payload);
        await WriteResultAsync(command, sessionId, outgoing, await swarmService.DeleteConfigAsync(request.ConfigId, cancellationToken), cancellationToken);
    }

    private async Task HandleSwarmSystemServiceCreateAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = CreateSystemSwarmServiceRequest.Parser.ParseFrom(command.Payload);
        await WriteResultAsync(
            command,
            sessionId,
            outgoing,
            await swarmService.CreateSystemServiceAsync(request.Map(), cancellationToken),
            SwarmMappers.Map,
            cancellationToken);
    }

    private async Task HandleSwarmSystemServiceUpdateAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = UpdateSystemSwarmServiceRequest.Parser.ParseFrom(command.Payload);
        await WriteResultAsync(
            command,
            sessionId,
            outgoing,
            await swarmService.UpdateSystemServiceAsync(request.Map(), cancellationToken),
            SwarmMappers.Map,
            cancellationToken);
    }

    private async Task HandleSwarmServiceLogsAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = SwarmLogsRequest.Parser.ParseFrom(command.Payload);
        await WriteResultAsync(command, sessionId, outgoing, await swarmService.GetServiceLogsAsync(request.ResourceId, request.Tail, cancellationToken), SwarmMappers.Map, cancellationToken);
    }

    private async Task HandleSwarmTaskLogsAsync(EdgeCommand command, string sessionId, ChannelWriter<AgentEnvelope> outgoing, CancellationToken cancellationToken)
    {
        var request = SwarmLogsRequest.Parser.ParseFrom(command.Payload);
        await WriteResultAsync(command, sessionId, outgoing, await swarmService.GetTaskLogsAsync(request.ResourceId, request.Tail, cancellationToken), SwarmMappers.Map, cancellationToken);
    }

    private static async Task WriteResultAsync<T>(
        EdgeCommand command,
        string sessionId,
        ChannelWriter<AgentEnvelope> outgoing,
        Result<T> result,
        Func<T, IMessage> map,
        CancellationToken cancellationToken)
    {
        if (!result.IsSuccess(out var value, out var error))
        {
            await WriteFailedAsync(command, sessionId, outgoing, error?.Message ?? "Edge command failed.", cancellationToken);
            return;
        }

        await WriteOutputAsync(command, sessionId, outgoing, map(value).ToByteArray(), cancellationToken);
        await WriteCompletedAsync(command, sessionId, outgoing, cancellationToken);
    }

    private static async Task PumpExecOutputAsync(
        EdgeCommand command,
        string sessionId,
        ChannelWriter<AgentEnvelope> outgoing,
        IExecSession session,
        CancellationToken cancellationToken)
    {
        await foreach (var chunk in session.Output.WithCancellation(cancellationToken))
        {
            await WriteOutputAsync(command, sessionId, outgoing, new ExecServerMessage
            {
                Output = new ExecOutput
                {
                    Data = ByteString.CopyFrom(chunk.Span),
                    Stream = StreamType.Stdout
                }
            }.ToByteArray(), cancellationToken);
        }
    }

    private static async Task PumpExecInputAsync(
        IExecSession session,
        ChannelReader<StreamInput> input,
        CancellationToken cancellationToken)
    {
        await foreach (var streamInput in input.ReadAllAsync(cancellationToken))
        {
            var message = ExecClientMessage.Parser.ParseFrom(streamInput.Payload);
            switch (message.MsgCase)
            {
                case ExecClientMessage.MsgOneofCase.Stdin when message.Stdin?.Data is { Length: > 0 }:
                    await session.SendAsync(message.Stdin.Data.Memory, cancellationToken);
                    break;
                case ExecClientMessage.MsgOneofCase.Resize when message.Resize is not null:
                    await session.ResizeAsync(message.Resize.Cols, message.Resize.Rows, cancellationToken);
                    break;
            }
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
    }

    private static async Task WriteResultAsync(
        EdgeCommand command,
        string sessionId,
        ChannelWriter<AgentEnvelope> outgoing,
        Result result,
        CancellationToken cancellationToken)
    {
        if (result.IsFailure(out var error))
        {
            await WriteFailedAsync(command, sessionId, outgoing, error.Message, cancellationToken);
            return;
        }

        await WriteCompletedAsync(command, sessionId, outgoing, cancellationToken);
    }

    private static async Task WriteResultWithoutPayloadAsync<T>(
        EdgeCommand command,
        string sessionId,
        ChannelWriter<AgentEnvelope> outgoing,
        Result<T> result,
        CancellationToken cancellationToken)
    {
        if (!result.IsSuccess(out _, out var error))
        {
            await WriteFailedAsync(command, sessionId, outgoing, error?.Message ?? "Edge command failed.", cancellationToken);
            return;
        }

        await WriteCompletedAsync(command, sessionId, outgoing, cancellationToken);
    }

    private static async Task WriteOutputAsync(
        EdgeCommand command,
        string sessionId,
        ChannelWriter<AgentEnvelope> outgoing,
        byte[] payload,
        CancellationToken cancellationToken)
        => await outgoing.WriteAsync(new AgentEnvelope
        {
            EnvelopeId = Guid.CreateVersion7().ToString("D"),
            SessionId = sessionId,
            CommandId = command.CommandId,
            CommandOutput = new CommandOutput { Payload = ByteString.CopyFrom(payload) }
        }, cancellationToken);

    private static async Task WriteCompletedAsync(
        EdgeCommand command,
        string sessionId,
        ChannelWriter<AgentEnvelope> outgoing,
        CancellationToken cancellationToken)
        => await outgoing.WriteAsync(new AgentEnvelope
        {
            EnvelopeId = Guid.CreateVersion7().ToString("D"),
            SessionId = sessionId,
            CommandId = command.CommandId,
            CommandCompleted = new CommandCompleted { StatusCode = 0 }
        }, cancellationToken);

    private static async Task WriteFailedAsync(
        EdgeCommand command,
        string sessionId,
        ChannelWriter<AgentEnvelope> outgoing,
        string message,
        CancellationToken cancellationToken)
        => await outgoing.WriteAsync(new AgentEnvelope
        {
            EnvelopeId = Guid.CreateVersion7().ToString("D"),
            SessionId = sessionId,
            CommandId = command.CommandId,
            CommandFailed = new CommandFailed
            {
                Message = message,
                Code = "command_failed"
            }
        }, cancellationToken);
}
