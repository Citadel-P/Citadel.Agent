using Application.Mappers;
using Citadel.Agent.Deployments.V1;
using Grpc.Core;
using Hosting.DockerClient.Services;
using Hosting.Extensions;

namespace Application.Services;

internal class DeploymentGrpcService(IDeploymentService deploymentService) : DeploymentService.DeploymentServiceBase
{
    public override async Task<ApplyDeploymentResponse> Apply(ApplyDeploymentRequest request, ServerCallContext context)
    {
        var command = new Hosting.DockerClient.Models.Deployments.ApplyDeploymentSpec(
            ImageId: request.ImageId,
            Name: request.Name,
            RestartPolicy: request.Spec?.LifeCycleSpec?.RestartPolicy.Map(),
            MemoryLimit: (long?) request.Spec?.ResourceSpec?.MemoryLimit,
            CpuQuota: (long?) request.Spec?.ResourceSpec?.CpuLimit,
            StopTimeout: request.Spec?.LifeCycleSpec?.StopTimeout,
            StopSignal: request.Spec?.LifeCycleSpec?.StopSignal.Map(),
            Labels: request.Spec?.Labels?.ToDictionary(kvp => kvp.Key, kvp => kvp.Value),
            Ports: request.Spec?.Ports?.ToList(),
            EnvVars: request.Spec?.EnvVars?.ToList(),
            Volumes: request.Spec?.Volumes?.ToList(),
            Networks: request.Spec?.Networks?.ToList(),
            Command: request.Spec?.Command?.ToList()
            );

        var result = await deploymentService.ApplyDeploymentAsync(command, context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(result, DeploymentMappers.Map);
    }
}
