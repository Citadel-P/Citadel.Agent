using Application.Mappers;
using Citadel.Swarm.V1;
using Grpc.Core;
using Hosting.DockerClient.Services;
using Hosting.Extensions;

namespace Application.Services;

internal sealed class SwarmGrpcService(ISwarmService swarmService)
    : Citadel.Swarm.V1.SwarmService.SwarmServiceBase
{
    public override async Task<ListSwarmNodesResponse> ListNodes(
        ListSwarmNodesRequest request,
        ServerCallContext context)
    {
        var result = await swarmService.ListNodesAsync(
            request.MaxItems,
            request.IncludeTaskCounts,
            context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(result, SwarmMappers.Map);
    }

    public override async Task<SwarmNodeMessage> InspectNode(
        InspectSwarmNodeRequest request,
        ServerCallContext context)
    {
        var result = await swarmService.InspectNodeAsync(request.NodeId, context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(result, SwarmMappers.Map);
    }

    public override async Task<ListSwarmServicesResponse> ListServices(ListSwarmServicesRequest request, ServerCallContext context) =>
        GrpcEndpointHandlers.HandleResult(await swarmService.ListServicesAsync(request.MaxItems, context.CancellationToken), SwarmMappers.Map);
    public override async Task<SwarmServiceMessage> InspectService(InspectSwarmServiceRequest request, ServerCallContext context) =>
        GrpcEndpointHandlers.HandleResult(await swarmService.InspectServiceAsync(request.ServiceId, context.CancellationToken), SwarmMappers.Map);
    public override async Task<SwarmLogsResponse> GetServiceLogs(SwarmLogsRequest request, ServerCallContext context) =>
        GrpcEndpointHandlers.HandleResult(await swarmService.GetServiceLogsAsync(request.ResourceId, request.Tail, context.CancellationToken), SwarmMappers.Map);
    public override async Task<ListSwarmTasksResponse> ListTasks(ListSwarmTasksRequest request, ServerCallContext context) =>
        GrpcEndpointHandlers.HandleResult(await swarmService.ListTasksAsync(request.MaxItems, context.CancellationToken), SwarmMappers.Map);
    public override async Task<SwarmTaskMessage> InspectTask(InspectSwarmTaskRequest request, ServerCallContext context) =>
        GrpcEndpointHandlers.HandleResult(await swarmService.InspectTaskAsync(request.TaskId, context.CancellationToken), SwarmMappers.Map);
    public override async Task<SwarmLogsResponse> GetTaskLogs(SwarmLogsRequest request, ServerCallContext context) =>
        GrpcEndpointHandlers.HandleResult(await swarmService.GetTaskLogsAsync(request.ResourceId, request.Tail, context.CancellationToken), SwarmMappers.Map);
    public override async Task<ListSwarmNetworksResponse> ListNetworks(ListSwarmNetworksRequest request, ServerCallContext context) =>
        GrpcEndpointHandlers.HandleResult(await swarmService.ListNetworksAsync(request.MaxItems, context.CancellationToken), SwarmMappers.Map);
    public override async Task<SwarmNetworkMessage> InspectNetwork(InspectSwarmNetworkRequest request, ServerCallContext context) =>
        GrpcEndpointHandlers.HandleResult(await swarmService.InspectNetworkAsync(request.NetworkId, context.CancellationToken), SwarmMappers.Map);
    public override async Task<ListSwarmSecretsResponse> ListSecrets(ListSwarmSecretsRequest request, ServerCallContext context) =>
        GrpcEndpointHandlers.HandleResult(await swarmService.ListSecretsAsync(request.MaxItems, context.CancellationToken), SwarmMappers.Map);
    public override async Task<SwarmSecretMessage> InspectSecret(InspectSwarmSecretRequest request, ServerCallContext context) =>
        GrpcEndpointHandlers.HandleResult(await swarmService.InspectSecretAsync(request.SecretId, context.CancellationToken), SwarmMappers.Map);
    public override async Task<ListSwarmConfigsResponse> ListConfigs(ListSwarmConfigsRequest request, ServerCallContext context) =>
        GrpcEndpointHandlers.HandleResult(await swarmService.ListConfigsAsync(request.MaxItems, context.CancellationToken), SwarmMappers.Map);
    public override async Task<SwarmConfigMessage> InspectConfig(InspectSwarmConfigRequest request, ServerCallContext context) =>
        GrpcEndpointHandlers.HandleResult(await swarmService.InspectConfigAsync(request.ConfigId, context.CancellationToken), SwarmMappers.Map);
}
