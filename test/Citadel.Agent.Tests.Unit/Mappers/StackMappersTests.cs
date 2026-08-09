using Application.Mappers;
using Citadel.Stacks.V1;

namespace Tests.Unit.Mappers;

public sealed class StackMappersTests
{
    [Fact]
    public void Map_ShouldPreserveSwarmOrchestrationMode()
    {
        var request = new StackApplyRequest
        {
            StackName = "demo",
            ComposeFileContent = "services:\n  api:\n    image: nginx\n",
            ProjectName = "demo",
            OrchestrationMode = StackOrchestrationMode.DockerSwarm,
            ConvertComposeProjectToSwarm = true
        };
        request.SourceFiles.Add(new StackSourceFile
        {
            RelativePath = "source/compose.yml",
            Content = Google.Protobuf.ByteString.CopyFrom([1, 2, 3])
        });
        var retained = new StackRetainedSwarmSecret
        {
            ComposeResourceName = "citadel-api-v1",
            DockerResourceName = "demo_citadel-api-v1"
        };
        retained.Mounts.Add(new StackRetainedSwarmSecretMount
        {
            ServiceName = "api",
            TargetName = "api-key"
        });
        request.RetainedSwarmSecrets.Add(retained);
        var retainedConfig = new StackRetainedSwarmConfig
        {
            ComposeResourceName = "settings-v1",
            DockerResourceName = "demo_settings-v1"
        };
        retainedConfig.Mounts.Add(new StackRetainedSwarmConfigMount
        {
            ServiceName = "api",
            TargetName = "/etc/demo/settings.yml"
        });
        request.RetainedSwarmConfigs.Add(retainedConfig);

        var command = request.Map();

        Assert.Equal(
            Hosting.DockerClient.Models.Stacks.StackOrchestrationMode.DockerSwarm,
            command.OrchestrationMode);
        Assert.True(command.ConvertComposeProjectToSwarm);
        Assert.Equal("source/compose.yml", Assert.Single(command.SourceFiles!).RelativePath);
        Assert.Equal([1, 2, 3], Assert.Single(command.SourceFiles!).Content);
        var mappedSecret = Assert.Single(command.RetainedSwarmSecrets!);
        Assert.Equal("demo_citadel-api-v1", mappedSecret.DockerResourceName);
        Assert.Equal("api-key", Assert.Single(mappedSecret.Mounts).TargetName);
        var mappedConfig = Assert.Single(command.RetainedSwarmConfigs!);
        Assert.Equal("demo_settings-v1", mappedConfig.DockerResourceName);
        Assert.Equal("/etc/demo/settings.yml", Assert.Single(mappedConfig.Mounts).TargetName);
    }
}
