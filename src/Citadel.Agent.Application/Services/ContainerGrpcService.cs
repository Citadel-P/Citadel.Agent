using Application.Mappers;
using Citadel.Agent.Common.V1;
using Citadel.Agent.Containers.V1;
using Google.Protobuf;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using Hosting.Common.ObjectPoolManager;
using Hosting.DockerClient.Services;
using Hosting.Extensions;
using Microsoft.Extensions.Logging;

namespace Application.Services;

/// <summary>
/// Grpc service to manage docker containers
/// </summary>
internal class ContainerGrpcService(IContainerService containerService, IObjectPoolManager objectPoolManager, ILogger<ContainerGrpcService> logger) : ContainerService.ContainerServiceBase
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
            AutoRemove: request.AutoRemove,
            RestartPolicy: request.RestartPolicy.Map(),
            Labels: request.Labels?.ToDictionary(),
            EnvVars: request.EnvVars?.ToList(),
            Ports: request.Ports?.ToList(),
            Volumes: request.Volumes?.ToList(),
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
            await foreach (var log in containerService.StreamLogsAsync(request.ContainerId, context.CancellationToken))
            {
                await responseStream.WriteAsync(new ContainerLogResponse { Log = ByteString.CopyFrom(log.Span) }, context.CancellationToken);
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

    public override async Task StreamContainerStats(StreamContainerStatsRequest request, IServerStreamWriter<ContainerMessage> responseStream, ServerCallContext context)
    {
        try
        {
            await foreach (var pooledContainer in containerService.StreamContainerStatsAsync(request.ContainerId, request.FetchIntervalMs, context.CancellationToken))
            {
                using var _ = pooledContainer;
                var container = objectPoolManager.Get<ContainerMessage>();
                var stats = objectPoolManager.Get<ContainerStatMessage>();
                ContainerMappers.Map(pooledContainer.Value, container, stats);
                try
                {
                    await responseStream.WriteAsync(container, context.CancellationToken);
                }
                finally
                {
                    objectPoolManager.Return(stats);
                    objectPoolManager.Return(container);
                }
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

    public override async Task StreamContainersStats(StreamContainersStatsRequest request, IServerStreamWriter<ContainersStatsResponse> responseStream, ServerCallContext context)
    {
        try
        {
            await foreach (var containers in containerService.StreamContainersStatsAsync(request.FetchIntervalMs, context.CancellationToken))
            {
                using var _ = containers;

                var containerDict = objectPoolManager.Get<Dictionary<string, ContainerStatMessage>>();
                containerDict.Clear();
                foreach (var kvp in containers.Value)
                {
                    var stat = objectPoolManager.Get<ContainerStatMessage>();
                    kvp.Value.Map(stat);
                    containerDict.Add(kvp.Key, stat);
                }
                try
                {
                    await responseStream.WriteAsync(new ContainersStatsResponse() { Containers = { containerDict } }, context.CancellationToken);
                }
                finally
                {
                    foreach (var stat in containerDict.Values)
                    {
                        objectPoolManager.Return(stat);
                    }
                    objectPoolManager.Return(containerDict);
                }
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
}
