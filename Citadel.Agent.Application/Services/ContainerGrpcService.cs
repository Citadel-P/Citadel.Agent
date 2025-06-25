using Citadel.Agent.Common.V1;
using Citadel.Agent.Containers.V1;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using Hosting.DockerClient;
using Hosting.DockerClient.Services;
using Hosting.Extensions;
using Mediator;
using Microsoft.Extensions.Logging;
using Application.Features.Containers.Commands;
using Application.Features.Containers.Queries;
using Application.Mappers;

namespace Application.Services;

/// <summary>
/// Grpc service to manage docker containers
/// </summary>
internal class ContainerGrpcService(
    IMediator mediator, 
    IDockerClient dockerClient, 
    IStreamService streamUtilService,
    IMonitorEventsService monitorEventsService,
    ILogger<ContainerGrpcService> logger) : Citadel.Agent.Containers.V1.ContainerService.ContainerServiceBase
{
    public override async Task<ListContainersResponse> List(ListContainersRequest request, ServerCallContext context)
    {
        var filters = request.Filters.ToDictionary(
            filter => filter.Key,
            filter => filter.Value.Options.ToDictionary(opt => opt.Key, opt => opt.Value)
        );

        var query = new ContainersList(request.All, request.Limit, request.Size, filters);
        var response = await mediator.Send(query, context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(response, v => v);
    }

    public override async Task<Empty> Start(ContainerIds request, ServerCallContext context)
    {
        var command = new PatchContainers([.. request.Ids], ContainerAction.START);
        var result = await mediator.Send(command, context.CancellationToken);
        return GrpcEndpointHandlers.HandleResultForNoContent<ContainersActionReply>(result);
    }

    public override async Task<Empty> Pause(ContainerIds request, ServerCallContext context)
    {
        var command = new PatchContainers([.. request.Ids], ContainerAction.PAUSE);
        var result = await mediator.Send(command, context.CancellationToken);
        return GrpcEndpointHandlers.HandleResultForNoContent<ContainersActionReply>(result);
    }

    public override async Task<Empty> Restart(ContainerIds request, ServerCallContext context)
    {
        var command = new PatchContainers([.. request.Ids], ContainerAction.RESTART);
        var result = await mediator.Send(command, context.CancellationToken);
        return GrpcEndpointHandlers.HandleResultForNoContent<ContainersActionReply>(result);
    }

    public override async Task<Empty> Unpause(ContainerIds request, ServerCallContext context)
    {
        var command = new PatchContainers([.. request.Ids], ContainerAction.UNPAUSE);
        var result = await mediator.Send(command, context.CancellationToken);
        return GrpcEndpointHandlers.HandleResultForNoContent<ContainersActionReply>(result);
    }

    public override async Task<Empty> Delete(DeleteContainerRequest request, ServerCallContext context)
    {
        var command = new DeleteContainers([.. request.Ids], request.V, request.Force, request.Link);
        var result = await mediator.Send(command, context.CancellationToken);
        return GrpcEndpointHandlers.HandleResultForNoContent<ContainersActionReply>(result);
    }

    public override async Task<Empty> Stop(ContainerIds request, ServerCallContext context)
    {
        var command = new PatchContainers([.. request.Ids], ContainerAction.STOP);
        var result = await mediator.Send(command, context.CancellationToken);
        return GrpcEndpointHandlers.HandleResultForNoContent<ContainersActionReply>(result);
    }

    /// <summary>
    /// Monitoring the Daemon events
    /// </summary>
    public override async Task StreamDaemonEvent(Empty request, IServerStreamWriter<DaemonEventResponse> responseStream, ServerCallContext context)
    {
        try
        {
            await foreach (var containerEvent in monitorEventsService.StreamEvents(context.CancellationToken))
            {
                if (containerEvent != null)
                {
                    await responseStream.WriteAsync(containerEvent.Map(), context.CancellationToken);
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
    public override async Task StreamContainerLogs(ContainerLogRequest request, IServerStreamWriter<ContainerLogResponse> responseStream, ServerCallContext context)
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
                await responseStream.WriteAsync(new ContainerLogResponse
                {
                    Log = streamEnumerator.Current
                }, context.CancellationToken);
            }
            else
            {
                // No logs received in timeout window
                await responseStream.WriteAsync(new ContainerLogResponse
                {
                    Log = "No logs available yet."
                }, context.CancellationToken);
            }

            // Continue streaming if more logs appear
            while (await streamEnumerator.MoveNextAsync())
            {
                await responseStream.WriteAsync(new ContainerLogResponse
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

    public override async Task StreamContainerStats(ContainerStatsRequest request, IServerStreamWriter<Citadel.Agent.Containers.V1.ContainerStatsResponse> responseStream, ServerCallContext context)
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

    public override async Task<InspectContainerResponse> Inspect(InspectContainerRequest request, ServerCallContext context)
    {
        var reply = await mediator.Send(new ContainerInspect(request.ContainerId), context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(reply, (v) => v);
    }

}
