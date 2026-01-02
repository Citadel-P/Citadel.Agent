using Citadel.Agent.Deployments.V1;
using Hosting.DockerClient.Models.Deployments;

namespace Application.Mappers;

internal static class DeploymentMappers
{
    internal static ApplyDeploymentResponse Map(this ApplyDeploymentResult result)
        => new()
        {
            ContainerId = result.ContainerId,
            DeployedContainerState = result.DeployedContainerState.Map()
        };

    internal static Hosting.DockerClient.RestartPolicyName? Map(this ContainerRestartPolicy policy)
    {
        return policy switch
        {
            ContainerRestartPolicy.Always => Hosting.DockerClient.RestartPolicyName.Always,
            ContainerRestartPolicy.OnFailure => Hosting.DockerClient.RestartPolicyName.OnFailure,
            ContainerRestartPolicy.UnlessStopped => Hosting.DockerClient.RestartPolicyName.UnlessStopped,
            ContainerRestartPolicy.No => Hosting.DockerClient.RestartPolicyName.No,
            _ => null
        };
    }

    internal static string? Map(this StopSignal signal)
    {
        return signal switch
        {
            StopSignal.Sigterm => "SIGTERM",
            StopSignal.Sigint => "SIGINT",
            StopSignal.Sigkill=> "SIGKILL",
            _ => null
        };
    }

    internal static Citadel.Agent.Deployments.V1.DeployedContainerState Map(this Hosting.DockerClient.Models.Deployments.DeployedContainerState state)
    {
        return state switch
        {
            Hosting.DockerClient.Models.Deployments.DeployedContainerState.Timeout => Citadel.Agent.Deployments.V1.DeployedContainerState.Timeout,
            Hosting.DockerClient.Models.Deployments.DeployedContainerState.Exited => Citadel.Agent.Deployments.V1.DeployedContainerState.Exited,
            Hosting.DockerClient.Models.Deployments.DeployedContainerState.Running => Citadel.Agent.Deployments.V1.DeployedContainerState.Running,
            _ => Citadel.Agent.Deployments.V1.DeployedContainerState.Exited,
        };
    }
}
