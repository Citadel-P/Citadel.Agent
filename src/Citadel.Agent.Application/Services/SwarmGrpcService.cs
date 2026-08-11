using Application.Mappers;
using Citadel.Swarm.V1;
using Grpc.Core;
using Google.Protobuf.WellKnownTypes;
using Hosting.DockerClient.Services;
using Hosting.Extensions;
using HostingSwarm = Hosting.DockerClient.Models.Swarm;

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

    public override async Task<Empty> UpdateNode(
        UpdateSwarmNodeRequest request,
        ServerCallContext context) =>
        GrpcEndpointHandlers.HandleResultForNoContent<object>(
            await swarmService.UpdateNodeAsync(
                new HostingSwarm.UpdateSwarmNodeCommand(
                    request.NodeId,
                    checked((long)request.VersionIndex),
                    request.Availability,
                    request.Labels.ToDictionary()),
                context.CancellationToken))!;

    public override async Task<ListSwarmServicesResponse> ListServices(ListSwarmServicesRequest request, ServerCallContext context) =>
        GrpcEndpointHandlers.HandleResult(await swarmService.ListServicesAsync(request.MaxItems, context.CancellationToken), SwarmMappers.Map);
    public override async Task<SwarmServiceMessage> InspectService(InspectSwarmServiceRequest request, ServerCallContext context) =>
        GrpcEndpointHandlers.HandleResult(await swarmService.InspectServiceAsync(request.ServiceId, context.CancellationToken), SwarmMappers.Map);
    public override async Task<SwarmServiceMutationResponse> CreateService(CreateManagedSwarmServiceRequest request, ServerCallContext context) =>
        GrpcEndpointHandlers.HandleResult(
            await swarmService.CreateServiceAsync(request.Map(), context.CancellationToken),
            SwarmMappers.Map);
    public override async Task<SwarmServiceMutationResponse> UpdateService(UpdateManagedSwarmServiceRequest request, ServerCallContext context) =>
        GrpcEndpointHandlers.HandleResult(
            await swarmService.UpdateServiceAsync(request.Map(), context.CancellationToken),
            SwarmMappers.Map);
    public override async Task<Empty> RestartService(RestartSwarmServiceRequest request, ServerCallContext context) =>
        GrpcEndpointHandlers.HandleResultForNoContent<object>(
            await swarmService.RestartServiceAsync(request.ServiceId, context.CancellationToken))!;
    public override async Task<Empty> DeleteService(DeleteManagedSwarmServiceRequest request, ServerCallContext context) =>
        GrpcEndpointHandlers.HandleResultForNoContent<object>(
            await swarmService.DeleteServiceAsync(request.Map(), context.CancellationToken))!;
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
    public override async Task<SwarmResourceCreateResponse> CreateSecret(CreateSwarmSecretRequest request, ServerCallContext context) =>
        GrpcEndpointHandlers.HandleResult(
            await swarmService.CreateSecretAsync(
                new HostingSwarm.CreateSwarmSecretCommand(request.Name, request.Data.ToByteArray(), request.Labels.ToDictionary()),
                context.CancellationToken),
            static value => new SwarmResourceCreateResponse { ResourceId = value.ResourceId });
    public override async Task<Empty> UpdateSecretLabels(UpdateSwarmResourceLabelsRequest request, ServerCallContext context) =>
        GrpcEndpointHandlers.HandleResultForNoContent<object>(
            await swarmService.UpdateSecretLabelsAsync(
                new HostingSwarm.UpdateSwarmSecretLabelsCommand(request.ResourceId, checked((long)request.VersionIndex), request.Labels.ToDictionary()),
                context.CancellationToken))!;
    public override async Task<Empty> DeleteSecret(DeleteSwarmSecretRequest request, ServerCallContext context) =>
        GrpcEndpointHandlers.HandleResultForNoContent<object>(
            await swarmService.DeleteSecretAsync(request.SecretId, context.CancellationToken))!;
    public override async Task<ListSwarmConfigsResponse> ListConfigs(ListSwarmConfigsRequest request, ServerCallContext context) =>
        GrpcEndpointHandlers.HandleResult(await swarmService.ListConfigsAsync(request.MaxItems, context.CancellationToken), SwarmMappers.Map);
    public override async Task<SwarmConfigMessage> InspectConfig(InspectSwarmConfigRequest request, ServerCallContext context) =>
        GrpcEndpointHandlers.HandleResult(await swarmService.InspectConfigAsync(request.ConfigId, context.CancellationToken), SwarmMappers.Map);
    public override async Task<SwarmConfigDataResponse> GetConfigData(InspectSwarmConfigRequest request, ServerCallContext context) =>
        GrpcEndpointHandlers.HandleResult(
            await swarmService.GetConfigDataAsync(request.ConfigId, context.CancellationToken),
            static data => new SwarmConfigDataResponse { Data = Google.Protobuf.ByteString.CopyFrom(data) });
    public override async Task<SwarmResourceCreateResponse> CreateConfig(CreateSwarmConfigRequest request, ServerCallContext context) =>
        GrpcEndpointHandlers.HandleResult(
            await swarmService.CreateConfigAsync(
                new HostingSwarm.CreateSwarmConfigCommand(request.Name, request.Data.ToByteArray(), request.Labels.ToDictionary()),
                context.CancellationToken),
            static value => new SwarmResourceCreateResponse { ResourceId = value.ResourceId });
    public override async Task<Empty> UpdateConfigLabels(UpdateSwarmResourceLabelsRequest request, ServerCallContext context) =>
        GrpcEndpointHandlers.HandleResultForNoContent<object>(
            await swarmService.UpdateConfigLabelsAsync(
                new HostingSwarm.UpdateSwarmConfigLabelsCommand(request.ResourceId, checked((long)request.VersionIndex), request.Labels.ToDictionary()),
                context.CancellationToken))!;
    public override async Task<Empty> DeleteConfig(DeleteSwarmConfigRequest request, ServerCallContext context) =>
        GrpcEndpointHandlers.HandleResultForNoContent<object>(
            await swarmService.DeleteConfigAsync(request.ConfigId, context.CancellationToken))!;

    public override async Task<SwarmServiceMutationResponse> CreateSystemService(
        CreateSystemSwarmServiceRequest request,
        ServerCallContext context) =>
        GrpcEndpointHandlers.HandleResult(
            await swarmService.CreateSystemServiceAsync(request.Map(), context.CancellationToken),
            SwarmMappers.Map);

    public override async Task<SwarmServiceMutationResponse> UpdateSystemService(
        UpdateSystemSwarmServiceRequest request,
        ServerCallContext context) =>
        GrpcEndpointHandlers.HandleResult(
            await swarmService.UpdateSystemServiceAsync(request.Map(), context.CancellationToken),
            SwarmMappers.Map);
}
