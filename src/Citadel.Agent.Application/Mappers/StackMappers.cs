using Citadel.Stacks.V1;
using Hosting.DockerClient.Models.Stacks;
using HostingStackApplyEventType = Hosting.DockerClient.Models.Stacks.StackApplyEventType;

namespace Application.Mappers;

internal static class StackMappers
{
    internal static StackApplyCommand Map(this StackApplyRequest request)
        => new(
            PlatformAddress: string.Empty,
            StackName: request.StackName,
            ComposeFileContent: request.HasComposeFileContent ? request.ComposeFileContent : null,
            ProjectName: request.HasProjectName ? request.ProjectName : null,
            EnvironmentFilePath: request.HasEnvironmentFilePath ? request.EnvironmentFilePath : null,
            RegistryAuth: request.HasRegistryAuth ? request.RegistryAuth : null,
            RegistryName: request.HasRegistryName ? request.RegistryName : null,
            RegistryHost: request.HasRegistryHost ? request.RegistryHost : null,
            DestroyBeforeDeploy: request.DestroyBeforeDeploy,
            EnvironmentVariables: request.EnvironmentVariables.Count == 0 ? null : request.EnvironmentVariables.ToArray(),
            PreDeploy: request.PreDeploy?.Map(),
            PostDeploy: request.PostDeploy?.Map(),
            ServiceNames: request.ServiceNames.Count == 0 ? null : request.ServiceNames.ToArray(),
            PullImages: request.PullImages,
            SourceWorkingDirectory: request.HasSourceWorkingDirectory ? request.SourceWorkingDirectory : null,
            SourceComposeFilePaths: request.SourceComposeFilePaths.Count == 0 ? null : request.SourceComposeFilePaths.ToArray(),
            SourceEnvFilePaths: request.SourceEnvFilePaths.Count == 0 ? null : request.SourceEnvFilePaths.ToArray(),
            LabelsOverrideFilePath: request.HasLabelsOverrideFilePath ? request.LabelsOverrideFilePath : null,
            GeneratedFilesDirectory: request.HasGeneratedFilesDirectory ? request.GeneratedFilesDirectory : null,
            SecretFiles: request.SecretFiles.Count == 0 ? null : request.SecretFiles.Select(Map).ToArray(),
            SecretTargetServiceNames: request.SecretTargetServiceNames.Count == 0 ? null : request.SecretTargetServiceNames.ToArray(),
            OrchestrationMode: request.OrchestrationMode == Citadel.Stacks.V1.StackOrchestrationMode.DockerSwarm
                ? Hosting.DockerClient.Models.Stacks.StackOrchestrationMode.DockerSwarm
                : Hosting.DockerClient.Models.Stacks.StackOrchestrationMode.DockerCompose,
            SourceFiles: request.SourceFiles.Count == 0
                ? null
                : request.SourceFiles.Select(file => new Hosting.DockerClient.Models.Stacks.StackSourceFile(
                    file.RelativePath,
                    file.Content.ToByteArray())).ToArray(),
            RetainedSwarmSecrets: request.RetainedSwarmSecrets.Count == 0
                ? null
                : request.RetainedSwarmSecrets.Select(secret =>
                    new Hosting.DockerClient.Models.Stacks.StackRetainedSwarmSecret(
                        secret.ComposeResourceName,
                        secret.DockerResourceName,
                        secret.Mounts.Select(static mount =>
                            new Hosting.DockerClient.Models.Stacks.StackRetainedSwarmSecretMount(
                                mount.ServiceName,
                                mount.TargetName)).ToArray())).ToArray(),
            RetainedSwarmConfigs: request.RetainedSwarmConfigs.Count == 0
                ? null
                : request.RetainedSwarmConfigs.Select(config =>
                    new Hosting.DockerClient.Models.Stacks.StackRetainedSwarmConfig(
                        config.ComposeResourceName,
                        config.DockerResourceName,
                        config.Mounts.Select(static mount =>
                            new Hosting.DockerClient.Models.Stacks.StackRetainedSwarmConfigMount(
                                mount.ServiceName,
                                mount.TargetName)).ToArray())).ToArray(),
            ConvertComposeProjectToSwarm: request.ConvertComposeProjectToSwarm);

    internal static StackApplyResponse Map(this Hosting.DockerClient.Models.Stacks.StackApplyResult result)
    {
        var response = new StackApplyResponse
        {
            Type = result.Type.Map()
        };

        if (result.Message is not null)
            response.Message = result.Message;

        if (result.ExitCode.HasValue)
            response.ExitCode = result.ExitCode.Value;

        if (result.StackStatus is not null)
            response.StackStatus = result.StackStatus;

        return response;
    }

    private static Hosting.DockerClient.Models.Stacks.StackCommand Map(this Citadel.Stacks.V1.StackCommand command)
        => new(
            Commands: command.Commands.ToList(),
            Path: string.IsNullOrWhiteSpace(command.Path) ? "./" : command.Path);

    private static Hosting.DockerClient.Models.Stacks.StackSecretFile Map(this Citadel.Stacks.V1.StackSecretFile secret)
        => new(
            secret.Name,
            secret.TargetPath,
            secret.Content);

    private static Citadel.Stacks.V1.StackApplyEventType Map(this HostingStackApplyEventType type)
        => type switch
        {
            HostingStackApplyEventType.StdOut => Citadel.Stacks.V1.StackApplyEventType.StdOut,
            HostingStackApplyEventType.StdErr => Citadel.Stacks.V1.StackApplyEventType.StdErr,
            HostingStackApplyEventType.SystemMessage => Citadel.Stacks.V1.StackApplyEventType.SystemMessage,
            HostingStackApplyEventType.CommandCompleted => Citadel.Stacks.V1.StackApplyEventType.CommandCompleted,
            _ => Citadel.Stacks.V1.StackApplyEventType.Unknown
        };
}
