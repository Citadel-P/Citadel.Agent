using Application.Mappers;
using Citadel.Containers.V1;
using Citadel.SharedModels.V1;
using Google.Protobuf;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using Hosting.DockerClient.Services;
using Hosting.Extensions;
using Microsoft.Extensions.Logging;

namespace Application.Services;

/// <summary>
/// Grpc service to manage docker containers
/// </summary>
internal class ContainerGrpcService(IContainerService containerService, ILogger<ContainerGrpcService> logger) : ContainerService.ContainerServiceBase
{
    public override async Task<ListContainersResponse> List(ListContainersRequest request, ServerCallContext context)
    {
       var filters = request.Filters.ToDictionary(
            filter => filter.Key,
            filter => (IDictionary<string, bool>)filter.Value.Options.ToDictionary(opt => opt.Key, opt => opt.Value)
        );

        var command = new Hosting.DockerClient.Models.Containers.ListContainersCommand(request.All, request.Limit, request.Size, filters ?? []);
        var response = await containerService.ListContainersAsync(command, context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(response, ContainerMappers.Map);
    }

    public override async Task<Empty> Start(ContainerIds request, ServerCallContext context)
    {
        var command = new Hosting.DockerClient.Models.Containers.PatchContainersCommand([.. request.Ids], Hosting.DockerClient.Models.Containers.ContainerAction.START);
        var result = await containerService.PatchAsync(command, context.CancellationToken);
        return GrpcEndpointHandlers.HandleResultForNoContent<ContainersActionReply>(result);
    }

    public override async Task<Empty> Pause(ContainerIds request, ServerCallContext context)
    {
        var command = new Hosting.DockerClient.Models.Containers.PatchContainersCommand([.. request.Ids], Hosting.DockerClient.Models.Containers.ContainerAction.PAUSE);
        var result = await containerService.PatchAsync(command, context.CancellationToken);
        return GrpcEndpointHandlers.HandleResultForNoContent<ContainersActionReply>(result);
    }

    public override async Task<Empty> Restart(ContainerIds request, ServerCallContext context)
    {
        var command = new Hosting.DockerClient.Models.Containers.PatchContainersCommand([.. request.Ids], Hosting.DockerClient.Models.Containers.ContainerAction.RESTART);
        var result = await containerService.PatchAsync(command, context.CancellationToken);
        return GrpcEndpointHandlers.HandleResultForNoContent<ContainersActionReply>(result);
    }

    public override async Task<Empty> Unpause(ContainerIds request, ServerCallContext context)
    {
        var command = new Hosting.DockerClient.Models.Containers.PatchContainersCommand([.. request.Ids], Hosting.DockerClient.Models.Containers.ContainerAction.UNPAUSE);
        var result = await containerService.PatchAsync(command, context.CancellationToken);
        return GrpcEndpointHandlers.HandleResultForNoContent<ContainersActionReply>(result);
    }

    public override async Task<Empty> Delete(DeleteContainerRequest request, ServerCallContext context)
    {
        var command = new Hosting.DockerClient.Models.Containers.DeleteContainersCommand([.. request.Ids], request.V, request.Force, request.Link);
        var result = await containerService.DeleteAsync(command, context.CancellationToken);
        return GrpcEndpointHandlers.HandleResultForNoContent<ContainersActionReply>(result);
    }

    public override async Task<Empty> Stop(ContainerIds request, ServerCallContext context)
    {
        var command = new Hosting.DockerClient.Models.Containers.PatchContainersCommand([.. request.Ids], Hosting.DockerClient.Models.Containers.ContainerAction.STOP);
        var result = await containerService.PatchAsync(command, context.CancellationToken);
        return GrpcEndpointHandlers.HandleResultForNoContent<ContainersActionReply>(result);
    }

    public override async Task<CreateContainerResponse> Create(CreateContainerRequest request, ServerCallContext context)
    {
        Dictionary<string, Hosting.DockerClient.EndpointSettings>? networks = [];
        foreach (var (k, v) in request.Networks ?? [])
        {
            networks[k] = v.Map();
        }
        var command = new Hosting.DockerClient.Models.Containers.CreateContainersCommand
        (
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
            Command: request.Command?.ToList()
        );
        var result = await containerService.CreateAsync(command, context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(result, v => new CreateContainerResponse() { ContainerId = v});
    }

    public override async Task<InspectContainerResponse> Inspect(InspectContainerRequest request, ServerCallContext context)
    {
        var result = await containerService.InspectAsync(request.ContainerId, context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(result, ContainerMappers.Map);
    }

    public override async Task StreamContainerLogs(ContainerLogRequest request, IServerStreamWriter<ContainerLogResponse> responseStream, ServerCallContext context)
    {
        try
        {
            await foreach (var log in containerService.StreamLogsAsync(
                               request.ContainerId,
                               context.CancellationToken,
                               follow: !request.HasFollow || request.Follow,
                               tail: request.Tail > 0 ? request.Tail : 100))
            {
                await responseStream.WriteAsync(new ContainerLogResponse { Log = ByteString.CopyFrom(log.Span) }, context.CancellationToken);
            }
        }
        catch (Exception ex)
        {
            if (context.CancellationToken.IsCancellationRequested)
            {
                // logger.LogInformation("Stream canceled");
            }
            else
            {
                logger.LogError(ex, "{Message}", ex.Message);
            }
        }
    }

    public override async Task StreamContainerStats(StreamContainerStatsRequest request, IServerStreamWriter<ContainerMessage> responseStream, ServerCallContext context)
    {
        try
        {
            await foreach (var container in containerService.StreamContainerStatsAsync(request.ContainerId, request.FetchIntervalMs, context.CancellationToken))
            {
                await responseStream.WriteAsync(container.Map(), context.CancellationToken);
            }
        }
        catch (Exception ex)
        {
            if (context.CancellationToken.IsCancellationRequested)
            {
                //logger.LogInformation("Stream canceled");
            }
            else
            {
                logger.LogError(ex, "{Message}", ex.Message);
            }
        }
    }

    public override async Task StreamContainersStats(StreamContainersStatsRequest request, IServerStreamWriter<ContainersStatsResponse> responseStream, ServerCallContext context)
    {
        try
        {
            await foreach (var containers in containerService.StreamContainersStatsAsync(request.FetchIntervalMs, context.CancellationToken))
            {
                await responseStream.WriteAsync(containers.Map(), context.CancellationToken);
            }
        }
        catch (Exception ex)
        {
            if (context.CancellationToken.IsCancellationRequested)
            {
                //logger.LogInformation("Stream canceled");
            }
            else
            {
                logger.LogError(ex, "{Message}", ex.Message);
            }
        }
    }

    public override async Task Exec(
    IAsyncStreamReader<ExecClientMessage> requestStream,
    IServerStreamWriter<ExecServerMessage> responseStream,
    ServerCallContext context)
    {
        IExecSession? session = null;
        Task? outputTask = null;

        int? pendingCols = null;
        int? pendingRows = null;

        try
        {
            while (await requestStream.MoveNext(context.CancellationToken))
            {
                var msg = requestStream.Current;

                // Session not created yet
                if (session is null)
                {
                    switch (msg.MsgCase)
                    {
                        case ExecClientMessage.MsgOneofCase.Resize:
                            // Buffer resize until Open arrives
                            if (msg.Resize is not null)
                            {
                                pendingCols = msg.Resize.Cols;
                                pendingRows = msg.Resize.Rows;
                            }
                            break;

                        case ExecClientMessage.MsgOneofCase.Open:
                            var open = msg.Open!;
                            if (string.IsNullOrWhiteSpace(open.ContainerId) || open.Cmd.Count == 0)
                            {
                                throw new RpcException(new Status(StatusCode.InvalidArgument, "container_id and cmd are required"));
                            }

                            session = GrpcEndpointHandlers.HandleResult(
                                await containerService.ExecAsync(open.ContainerId, [.. open.Cmd], context.CancellationToken),
                                s => s)!;

                            // Apply buffered resize if any
                            if (pendingCols.HasValue && pendingRows.HasValue)
                            {
                                await session.ResizeAsync(pendingCols.Value, pendingRows.Value, context.CancellationToken)
                                             .ConfigureAwait(false);
                            }

                            // Start output pump
                            outputTask = StreamOutputAsync(session, responseStream, context.CancellationToken);
                            break;

                        case ExecClientMessage.MsgOneofCase.Stdin:
                            throw new RpcException(new Status(StatusCode.FailedPrecondition, "Open must be sent before stdin"));

                        case ExecClientMessage.MsgOneofCase.None:
                        default:
                            throw new RpcException(new Status(StatusCode.InvalidArgument, "Invalid exec client message"));
                    }

                    continue;
                }

                // Session already created
                switch (msg.MsgCase)
                {
                    case ExecClientMessage.MsgOneofCase.Stdin:
                        if (msg.Stdin?.Data is { Length: > 0 })
                        {
                            await session.SendAsync(msg.Stdin.Data.Memory, context.CancellationToken)
                                         .ConfigureAwait(false);
                        }
                        break;

                    case ExecClientMessage.MsgOneofCase.Resize:
                        if (msg.Resize is not null)
                        {
                            await session.ResizeAsync(msg.Resize.Cols, msg.Resize.Rows, context.CancellationToken)
                                         .ConfigureAwait(false);
                        }
                        break;

                    case ExecClientMessage.MsgOneofCase.Open:
                        throw new RpcException(new Status(StatusCode.InvalidArgument, "Open already received"));

                    case ExecClientMessage.MsgOneofCase.None:
                    default:
                        throw new RpcException(new Status(StatusCode.InvalidArgument, "Invalid exec client message"));
                }
            }
        }
        catch (Exception ex)
        {
            if (context.CancellationToken.IsCancellationRequested)
            {
                //logger.LogInformation("Stream canceled");
            }
            else
            {
                logger.LogError(ex, "{Message}", ex.Message);
            }
        }
        finally
        {
            if (session is not null)
            {
                await session.DisposeAsync().ConfigureAwait(false);
            }

            if (outputTask is not null)
            {
                await outputTask.ConfigureAwait(false);
            }
        }
    }

    public override async Task ExecBinary(
        ExecBinaryRequest request,
        IServerStreamWriter<ExecServerMessage> responseStream,
        ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.ContainerId) || request.Cmd.Count == 0)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "container_id and cmd are required"));
        }

        var result = await containerService.ExecBinaryAsync(
            new Hosting.DockerClient.Models.Containers.BinaryExecCommand(
                request.ContainerId,
                [.. request.Cmd],
                request.Env.Count == 0 ? null : request.Env.ToDictionary(kvp => kvp.Key, kvp => kvp.Value),
                request.AttachStdout ?? true,
                request.AttachStderr ?? true,
                request.Tty),
            context.CancellationToken);

        var session = GrpcEndpointHandlers.HandleResult(result, s => s)!;
        await using (session.ConfigureAwait(false))
        {
            try
            {
                await foreach (var chunk in session.Output.WithCancellation(context.CancellationToken))
                {
                    await responseStream.WriteAsync(new ExecServerMessage
                    {
                        Output = new ExecOutput
                        {
                            Data = ByteString.CopyFrom(chunk.Data.Span),
                            Stream = chunk.Stream == Hosting.DockerClient.Models.Containers.BinaryExecStream.Stderr
                                ? StreamType.Stderr
                                : StreamType.Stdout
                        }
                    }, context.CancellationToken).ConfigureAwait(false);
                }

                var exitCode = await session.GetExitCodeAsync(context.CancellationToken).ConfigureAwait(false);
                await responseStream.WriteAsync(new ExecServerMessage
                {
                    Exit = new ExecExit { ExitCode = exitCode ?? -1 }
                }, context.CancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (context.CancellationToken.IsCancellationRequested)
            {
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Binary exec failed for container {ContainerId}", request.ContainerId);
                await responseStream.WriteAsync(new ExecServerMessage
                {
                    Error = new ExecError { Message = ex.Message }
                }, CancellationToken.None).ConfigureAwait(false);
            }
        }
    }

    private static async Task StreamOutputAsync(
        IExecSession session,
        IServerStreamWriter<ExecServerMessage> responseStream,
        CancellationToken ct)
    {
        await foreach (var chunk in session.Output.WithCancellation(ct))
        {
            await responseStream.WriteAsync(new ExecServerMessage
            {
                Output = new ExecOutput
                {
                    Data = ByteString.CopyFrom(chunk.Span),
                    Stream = StreamType.Stdout
                }
            }, ct).ConfigureAwait(false);
        }
    }

}
