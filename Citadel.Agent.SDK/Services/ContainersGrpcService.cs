using Agent.Server.Containers;
using Citadel.Common;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using Hosting.Extensions;
using Mediator;
using Microsoft.Extensions.Logging;
using SDK.Features.Containers.Commands;
using SDK.Features.Containers.Queries;

namespace SDK.Services;

/// <summary>
/// Grpc service to manage docker containers
/// </summary>
internal class ContainersGrpcService(
    IMediator mediator, 
    IDockerClient dockerClient, 
    IStreamUtilService streamUtilService,
    IMonitorEventsService monitorEventsService,
    ILogger<ContainersGrpcService> logger) : Containers.ContainersBase
{
    public override async Task<ContainersListReply> ListContainers(ContainersListMessage request, ServerCallContext context)
    {
        var filters = request.Filters.ToDictionary(
            filter => filter.Key,
            filter => filter.Value.Options.ToDictionary(opt => opt.Key, opt => opt.Value)
        );

        var query = new ContainersList(request.All, request.Limit, request.Size, filters);
        var response = await mediator.Send(query, context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(response, v => v);
    }

    public override async Task<Empty> StartContainers(ContainersId request, ServerCallContext context)
    {
        var command = new PatchContainers([.. request.Ids], ContainerAction.START);
        var result = await mediator.Send(command, context.CancellationToken);
        return GrpcEndpointHandlers.HandleResultForNoContent<ContainersActionReply>(result);
    }

    public override async Task<Empty> PauseContainers(ContainersId request, ServerCallContext context)
    {
        var command = new PatchContainers([.. request.Ids], ContainerAction.PAUSE);
        var result = await mediator.Send(command, context.CancellationToken);
        return GrpcEndpointHandlers.HandleResultForNoContent<ContainersActionReply>(result);
    }

    public override async Task<Empty> RestartContainers(ContainersId request, ServerCallContext context)
    {
        var command = new PatchContainers([.. request.Ids], ContainerAction.RESTART);
        var result = await mediator.Send(command, context.CancellationToken);
        return GrpcEndpointHandlers.HandleResultForNoContent<ContainersActionReply>(result);
    }

    public override async Task<Empty> UnpauseContainers(ContainersId request, ServerCallContext context)
    {
        var command = new PatchContainers([.. request.Ids], ContainerAction.UNPAUSE);
        var result = await mediator.Send(command, context.CancellationToken);
        return GrpcEndpointHandlers.HandleResultForNoContent<ContainersActionReply>(result);
    }

    public override async Task<Empty> DeleteContainers(DeleteContainersMessage request, ServerCallContext context)
    {
        var command = new DeleteContainers([.. request.Ids], request.V, request.Force, request.Link);
        var result = await mediator.Send(command, context.CancellationToken);
        return GrpcEndpointHandlers.HandleResultForNoContent<ContainersActionReply>(result);
    }

    public override async Task<Empty> StopContainers(ContainersId request, ServerCallContext context)
    {
        var command = new PatchContainers([.. request.Ids], ContainerAction.STOP);
        var result = await mediator.Send(command, context.CancellationToken);
        return GrpcEndpointHandlers.HandleResultForNoContent<ContainersActionReply>(result);
    }

    /// <summary>
    /// Monitoring the Daemon events
    /// </summary>
    public override async Task StreamDaemonEvent(Empty request, IServerStreamWriter<DaemonEventReply> responseStream, ServerCallContext context)
    {
        try
        {
            await foreach (var containerEvent in monitorEventsService.StreamEvents(context.CancellationToken))
            {
                if (containerEvent != null)
                {
                    await responseStream.WriteAsync(containerEvent, context.CancellationToken);
                }
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Message}", ex.Message);
        }
    }

    /// <summary>
    /// Stream container logs
    /// </summary>
    public override async Task StreamContainerLogs(ContainerLogRequest request, IServerStreamWriter<ContainerLogReply> responseStream, ServerCallContext context)
    {
        try
        {
            // Detect and report early if there are no logs available for the given container
            var stream = dockerClient.ContainerLogs(
                id: request.ContainerId,
                follow: true,
                stdout: true,
                stderr: true,
                since: 0,
                until: 0,
                timestamps: true,
                tail: "50",
                cancellationToken: context.CancellationToken);

            var streamEnumerator = streamUtilService.MonitorStreamForMessagesAsync(stream, context.CancellationToken).GetAsyncEnumerator(context.CancellationToken);

            var hasOutput = false;
            var timeout = Task.Delay(TimeSpan.FromSeconds(3), context.CancellationToken);

            // Wait for first log or timeout
            if (await Task.WhenAny(streamEnumerator.MoveNextAsync().AsTask(), timeout) is Task<bool> firstResult && await firstResult)
            {
                hasOutput = true;
                await responseStream.WriteAsync(new ContainerLogReply
                {
                    Log = streamEnumerator.Current
                }, context.CancellationToken);
            }
            else
            {
                // No logs received in timeout window
                await responseStream.WriteAsync(new ContainerLogReply
                {
                    Log = "No logs available yet."
                }, context.CancellationToken);
            }

            // Continue streaming if more logs appear
            while (await streamEnumerator.MoveNextAsync())
            {
                await responseStream.WriteAsync(new ContainerLogReply
                {
                    Log = streamEnumerator.Current
                }, context.CancellationToken);

                await Task.Delay(100, context.CancellationToken);
            }
        }
        catch (Exception ex)
        {
            if (context.CancellationToken.IsCancellationRequested)
            {
                logger.LogInformation("Stream canceled for container {ContainerId}", request.ContainerId);
            }
            else
            {
                logger.LogError(ex, "{Message}", ex.Message);
            }
        }
    }

    /// <summary>
    /// Stream containers stats
    /// </summary>
    public override async Task StreamContainersStats(ContainersStatsRequest request, IServerStreamWriter<ContainersStatsReply> responseStream, ServerCallContext context)
    {
        try
        {
            await foreach (var containers in mediator.CreateStream(new StreamContainersStats(request.FetchIntervalMs), context.CancellationToken))
            {
                await responseStream.WriteAsync(containers, context.CancellationToken);
            }
        }
        catch (Exception ex)
        {
            if (context.CancellationToken.IsCancellationRequested)
            {
                logger.LogInformation("Stream canceled");
            }
            else
            {
                logger.LogError(ex, "{Message}", ex.Message);
            }
        }
    }

    /// <summary>
    /// Inspect container
    /// </summary>
    public override async Task<ContainerInspectReply> InspectContainer(InspectContainerRequest request, ServerCallContext context)
    {
        var reply = await mediator.Send(new ContainerInspect(request.ContainerId), context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(reply, (v) => v);
    }

}
