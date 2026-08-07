using Application.Mappers;
using Citadel.Swarm.V1;
using Hosting.DockerClient.Models.Swarm;

namespace Tests.Unit.Mappers;

public sealed class SwarmMapperTests
{
    [Fact]
    public void TaskMapper_ShouldPreserveTheRuntimeContainerId()
    {
        var task = new SwarmTaskResult(
            "task-1",
            1,
            "web.1",
            "service-1",
            1,
            "node-1",
            "Running",
            "Running",
            null,
            null,
            "nginx:latest",
            [],
            null,
            null,
            null,
            "container-1");

        var message = task.Map();

        Assert.Equal("container-1", message.ContainerId);
    }

    [Fact]
    public void ServiceMapper_ShouldPreserveTheAdoptionDefinitionAndWarnings()
    {
        var service = new SwarmServiceResult(
            "service-1",
            7,
            "web",
            "Replicated",
            "nginx:latest",
            2,
            2,
            "Completed",
            null,
            [],
            ["network-1"],
            [],
            [],
            new Dictionary<string, string>(),
            null,
            null,
            "runtime-hash",
            0,
            new SwarmServiceMutationSpec(
                "nginx:latest",
                "Replicated",
                2,
                ["nginx"],
                [],
                ["APP_ENV=production"],
                null,
                null,
                null,
                null,
                [],
                ["network-1"],
                [],
                [],
                [],
                null,
                [],
                null,
                null),
            ["Custom log driver settings are not represented by managed Services."]);

        var message = service.Map();

        Assert.NotNull(message.Definition);
        Assert.Equal("nginx:latest", message.Definition.Image);
        Assert.Equal(2, message.Definition.Replicas);
        Assert.Equal("network-1", Assert.Single(message.Definition.NetworkIds));
        Assert.Equal("APP_ENV=production", Assert.Single(message.Definition.Environment));
        Assert.Equal(service.AdoptionWarnings, message.AdoptionWarnings);
    }

    [Fact]
    public void ManagedServiceUpdateMapper_ShouldPreserveCompleteTypedMutationSpec()
    {
        var operationId = Guid.CreateVersion7();
        var request = new UpdateManagedSwarmServiceRequest
        {
            OperationId = operationId.ToString("D"),
            ServiceId = "service-1",
            VersionIndex = 12,
            RegistryAuth = "registry-auth",
            Spec = new SwarmServiceMutationSpecMessage
            {
                Image = "registry.example/nginx@sha256:applied",
                SchedulingMode = "Replicated",
                Replicas = 3,
                User = "101",
                WorkingDirectory = "/srv/app",
                StopGracePeriodNanoseconds = 10_000_000_000,
                ForceUpdate = 1,
                Resources = new SwarmResourceSpecMessage
                {
                    LimitNanoCpus = 1_000_000_000,
                    LimitMemoryBytes = 536_870_912
                },
                RestartPolicy = new SwarmRestartPolicySpecMessage
                {
                    Condition = "OnFailure",
                    DelayNanoseconds = 5_000_000_000,
                    MaximumAttempts = 3
                },
                UpdatePolicy = new SwarmUpdatePolicySpecMessage
                {
                    Parallelism = 2,
                    DelayNanoseconds = 2_000_000_000,
                    Order = "StartFirst",
                    FailureAction = "Pause"
                }
            }
        };
        request.Labels["com.citadel.operation-id"] = operationId.ToString("D");
        request.Spec.Command.Add("nginx");
        request.Spec.Arguments.Add(["-g", "daemon off;"]);
        request.Spec.Environment.Add("APP_ENV=test");
        request.Spec.NetworkIds.Add("network-1");
        request.Spec.PlacementConstraints.Add("node.role==worker");
        request.Spec.Ports.Add(new SwarmPortSpecMessage
        {
            TargetPort = 80,
            PublishedPort = 8080,
            Protocol = "tcp",
            PublishMode = "Ingress"
        });
        request.Spec.Mounts.Add(new SwarmMountSpecMessage
        {
            Kind = "Volume", Source = "data", Target = "/data", ReadOnly = false
        });
        request.Spec.Secrets.Add(new SwarmSecretReferenceSpecMessage
        {
            Id = "secret-1", Name = "database-password", TargetName = "database-password"
        });
        request.Spec.Configs.Add(new SwarmConfigReferenceSpecMessage
        {
            Id = "config-1", Name = "application-config", TargetName = "application-config"
        });

        var command = request.Map();

        Assert.Equal(operationId, command.OperationId);
        Assert.Equal(12, command.VersionIndex);
        Assert.Equal("registry-auth", command.RegistryAuth);
        Assert.Equal(3, command.Spec.Replicas);
        Assert.Equal(1, command.Spec.ForceUpdate);
        Assert.Equal("network-1", Assert.Single(command.Spec.NetworkIds));
        Assert.Equal("/data", Assert.Single(command.Spec.Mounts).Target);
        Assert.Equal("secret-1", Assert.Single(command.Spec.Secrets).Id);
        Assert.Equal("config-1", Assert.Single(command.Spec.Configs).Id);
        Assert.Equal(1_000_000_000, command.Spec.Resources?.LimitNanoCpus);
        Assert.Equal(2, command.Spec.UpdatePolicy?.Parallelism);
    }
}
