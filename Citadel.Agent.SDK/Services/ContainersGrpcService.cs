using Agent.Server.Containers;
using Citadel.Common;
using Grpc.Core;
using Hosting.Extensions;
using Mediator;
using SDK.Features.Containers.Commands;
using SDK.Features.Containers.Queries;

namespace SDK.Services;

/// <summary>
/// Grpc service for containers
/// </summary>
internal class ContainersGrpcService(IMediator mediator) : Containers.ContainersBase
{
    public override async Task<ContainersListReply> ListContainers(ContainersListMessage request, ServerCallContext context)
    {
        IDictionary<string, IDictionary<string, bool>> filters = new Dictionary<string, IDictionary<string, bool>>();
        foreach (var filter in request.Filters)
        {
            var result = new Dictionary<string, bool>();
            foreach (var opt in filter.Value.Options)
            {
                result.Add(opt.Key, opt.Value);
            }
            filters.Add(filter.Key, result);
        }
        var query = new ListContainers(request.All, request.Limit, request.Size, filters);
        var response = await mediator.Send(query, context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(response, Mapper.Map);
    }

    public override async Task<StreamLogsReply> StreamContainerLogs(StreamLogsMessage request, ServerCallContext context)
    {
        var command = new StreamContainerLogs(request.ContainerId, Guid.Parse(request.RequestId), request.RequestedLogAction);
        var result = await mediator.Send(command, context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(result, Mapper.Map);
    }

    public override async Task<ContainersActionReply> StartContainers(ContainersId request, ServerCallContext context)
    {
        var command = new PatchContainers([.. request.Ids], ContainerAction.START);
        var result = await mediator.Send(command, context.CancellationToken);
        return GrpcEndpointHandlers.HandleResultForNoContent<ContainersActionReply>(result);
    }

    public override async Task<ContainersActionReply> PauseContainers(ContainersId request, ServerCallContext context)
    {
        var command = new PatchContainers([.. request.Ids], ContainerAction.PAUSE);
        var result = await mediator.Send(command, context.CancellationToken);
        return GrpcEndpointHandlers.HandleResultForNoContent<ContainersActionReply>(result);
    }

    public override async Task<ContainersActionReply> RestartContainers(ContainersId request, ServerCallContext context)
    {
        var command = new PatchContainers([.. request.Ids], ContainerAction.RESTART);
        var result = await mediator.Send(command, context.CancellationToken);
        return GrpcEndpointHandlers.HandleResultForNoContent<ContainersActionReply>(result);
    }

    public override async Task<ContainersActionReply> UnpauseContainers(ContainersId request, ServerCallContext context)
    {
        var command = new PatchContainers([.. request.Ids], ContainerAction.UNPAUSE);
        var result = await mediator.Send(command, context.CancellationToken);
        return GrpcEndpointHandlers.HandleResultForNoContent<ContainersActionReply>(result);
    }

    public override async Task<ContainersActionReply> DeleteContainers(ContainersId request, ServerCallContext context)
    {
        var command = new PatchContainers([.. request.Ids], ContainerAction.DELETE);
        var result = await mediator.Send(command, context.CancellationToken);
        return GrpcEndpointHandlers.HandleResultForNoContent<ContainersActionReply>(result);
    }

    public override async Task<ContainersActionReply> StopContainers(ContainersId request, ServerCallContext context)
    {
        var command = new PatchContainers([.. request.Ids], ContainerAction.STOP);
        var result = await mediator.Send(command, context.CancellationToken);
        return GrpcEndpointHandlers.HandleResultForNoContent<ContainersActionReply>(result);
    }

}

internal static class Mapper
{
    public static ContainersListReply Map(IEnumerable<ContainerSummary> containers)
    {
        return new ContainersListReply
        {
            Containers = { containers.Select(Map) }
        };
    }

    public static ContainerMessage Map(ContainerSummary container)
    {
        return new ContainerMessage
        {
            Id = container.Id,
            Name = container.Names.FirstOrDefault(),
            Image = container.Image,
            State = container.State,
            Created = container.Created.Value,
            Command = container.Command,
            ImageID = container.ImageID,
            SizeRootFs = container.SizeRootFs.Value,
            SizeRw = container.SizeRw.Value,
            Status = container.Status,
            ContainerStatMessage = new ContainerStatMessage (),
            Labels = { container.Labels.ToDictionary() },
            Ports = { container.Ports.Select(Map) }
        };
    }

    public static PortMessage Map(Port port)
    {
        return new PortMessage
        {
            IP = port.IP,
            PrivatePort = port.PrivatePort,
            PublicPort = port.PublicPort.Value,
            Type = port.Type.ToString()
        };
    }

    public static StreamLogsReply Map(string jobId) { return new StreamLogsReply { JobId = jobId }; }
}
