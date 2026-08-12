using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Channels;
using Application.EdgeAgents;
using Citadel.Containers.V1;
using Citadel.Edge.V1;
using Citadel.Images.V1;
using Citadel.Platforms.V1;
using Citadel.SharedModels.V1;
using Citadel.Swarm.V1;
using Citadel.Volumes.V1;
using Google.Protobuf;
using Hosting.DockerClient;
using Hosting.DockerClient.HttpClient;
using Hosting.DockerClient.Models.Containers;
using Hosting.DockerClient.Models.Images;
using Hosting.DockerClient.Models.Platforms;
using Hosting.DockerClient.Models.Swarm;
using Hosting.DockerClient.Models.Volumes;
using Hosting.DockerClient.Services;
using LightResults;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Tests.Unit.EdgeAgents;

public sealed class EdgeCommandDispatcherTests
{
    [Fact]
    public async Task DispatchAsync_SwarmNodeProfile_ShouldRejectManagerAndUndeliveredMutationCommands()
    {
        var fixture = CreateFixture("swarm-node");
        var deniedKinds = new[]
        {
            EdgeCommandKind.SwarmNodeList,
            EdgeCommandKind.StackApplyStream,
            EdgeCommandKind.DeploymentApply,
            EdgeCommandKind.ImageBuildStream,
            EdgeCommandKind.ImagePullStream,
            EdgeCommandKind.NetworkDelete
        };

        foreach (var kind in deniedKinds)
        {
            var outgoing = Channel.CreateUnbounded<AgentEnvelope>();
            await fixture.Dispatcher.DispatchAsync(
                CreateCommand(kind, new Google.Protobuf.WellKnownTypes.Empty()),
                "session-1",
                outgoing.Writer,
                Channel.CreateUnbounded<StreamInput>().Reader,
                TestContext.Current.CancellationToken);

            var response = await ReadEnvelopeAsync(outgoing.Reader);
            Assert.NotNull(response.CommandFailed);
            Assert.Contains("not allowed", response.CommandFailed.Message, StringComparison.OrdinalIgnoreCase);
        }

        fixture.SwarmService.VerifyNoOtherCalls();
        fixture.StackService.VerifyNoOtherCalls();
        fixture.DeploymentService.VerifyNoOtherCalls();
        fixture.ImageService.VerifyNoOtherCalls();
        fixture.VolumeService.VerifyNoOtherCalls();
        fixture.NetworkService.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(EdgeCommandKind.ContainerCreate)]
    [InlineData(EdgeCommandKind.ContainerExecBinary)]
    public async Task DispatchAsync_SwarmNodeProfile_ShouldRejectUnscopedHelperCommands(
        EdgeCommandKind kind)
    {
        var fixture = CreateFixture("swarm-node");
        var outgoing = Channel.CreateUnbounded<AgentEnvelope>();

        await fixture.Dispatcher.DispatchAsync(
            CreateCommand(kind, new Google.Protobuf.WellKnownTypes.Empty()),
            "session-1",
            outgoing.Writer,
            Channel.CreateUnbounded<StreamInput>().Reader,
            TestContext.Current.CancellationToken);

        Assert.NotNull((await ReadEnvelopeAsync(outgoing.Reader)).CommandFailed);
        fixture.ContainerService.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task DispatchAsync_SwarmNodeProfile_ShouldCreateOnlyConstrainedVolumeHelper()
    {
        var fixture = CreateFixture("swarm-node");
        var request = new CreateContainerRequest
        {
            ImageId = "citadel-agent:1.0",
            Name = "citadel-volume-helper-test",
            WorkingDir = "/app",
            User = "0",
            MemoryLimit = 128L * 1024 * 1024,
            MemorySwap = 128L * 1024 * 1024,
            PidsLimit = 64,
            Privileged = false,
            ReadonlyRootfs = true,
            NetworkMode = "none",
            Labels =
            {
                ["citadel.volume-browser"] = "true",
                ["citadel.volume-name"] = "data"
            },
            EntryPoint = { "/app/Citadel.Agent.VolumeHelper" },
            Command = { "volume-helper", "idle" },
            CapAdd = { "DAC_READ_SEARCH" },
            CapDrop = { "ALL" },
            SecurityOpt = { "no-new-privileges" },
            Mounts =
            {
                new Citadel.SharedModels.V1.Mount
                {
                    Target = "/data",
                    Source = "data",
                    Type = "volume",
                    ReadOnly = true
                }
            }
        };
        fixture.ContainerService
            .Setup(service => service.CreateAsync(
                It.Is<CreateContainersCommand>(value =>
                    value.Name == request.Name
                    && value.Mounts != null
                    && value.Mounts.Single().Source == "data"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success("helper-id"));
        var outgoing = Channel.CreateUnbounded<AgentEnvelope>();

        await fixture.Dispatcher.DispatchAsync(
            CreateCommand(EdgeCommandKind.ContainerCreate, request),
            "session-1",
            outgoing.Writer,
            Channel.CreateUnbounded<StreamInput>().Reader,
            TestContext.Current.CancellationToken);

        var output = CreateContainerResponse.Parser.ParseFrom(
            (await ReadEnvelopeAsync(outgoing.Reader)).CommandOutput.Payload);
        Assert.Equal("helper-id", output.ContainerId);
        Assert.NotNull((await ReadEnvelopeAsync(outgoing.Reader)).CommandCompleted);
        fixture.ContainerService.Verify(
            service => service.CreateAsync(It.IsAny<CreateContainersCommand>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task DispatchAsync_SwarmNodeProfile_ShouldCreateConstrainedBackupHelper()
    {
        var fixture = CreateFixture("swarm-node");
        var request = new CreateContainerRequest
        {
            ImageId = "citadel-core:1.0",
            Name = "citadel-backup-helper-test",
            WorkingDir = "/tmp",
            User = "0",
            MemoryLimit = 512L * 1024 * 1024,
            MemorySwap = 512L * 1024 * 1024,
            PidsLimit = 128,
            AutoRemove = true,
            Privileged = false,
            ReadonlyRootfs = false,
            Labels =
            {
                ["citadel.backup-helper"] = "true",
                ["citadel.platform-id"] = "platform-1"
            },
            EntryPoint = { "/bin/sh" },
            Command = { "-c", "trap 'exit 0' TERM INT; sleep 600" },
            CapAdd = { "DAC_READ_SEARCH", "FOWNER" },
            CapDrop = { "ALL" },
            SecurityOpt = { "no-new-privileges" },
            Mounts =
            {
                new Citadel.SharedModels.V1.Mount
                {
                    Target = "/source",
                    Source = "data",
                    Type = "volume",
                    ReadOnly = true
                }
            }
        };
        fixture.ContainerService
            .Setup(service => service.CreateAsync(
                It.Is<CreateContainersCommand>(value =>
                    value.Name == request.Name
                    && value.Mounts != null
                    && value.Mounts.Single().Source == "data"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success("backup-helper-id"));
        var outgoing = Channel.CreateUnbounded<AgentEnvelope>();

        await fixture.Dispatcher.DispatchAsync(
            CreateCommand(EdgeCommandKind.ContainerCreate, request),
            "session-1",
            outgoing.Writer,
            Channel.CreateUnbounded<StreamInput>().Reader,
            TestContext.Current.CancellationToken);

        var output = CreateContainerResponse.Parser.ParseFrom(
            (await ReadEnvelopeAsync(outgoing.Reader)).CommandOutput.Payload);
        Assert.Equal("backup-helper-id", output.ContainerId);
        Assert.NotNull((await ReadEnvelopeAsync(outgoing.Reader)).CommandCompleted);
    }

    [Fact]
    public async Task DispatchAsync_SwarmNodeProfile_ShouldExecResticOnlyInOwnedBackupHelper()
    {
        var fixture = CreateFixture("swarm-node");
        fixture.ContainerService
            .Setup(service => service.InspectAsync("backup-helper-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success(new ContainerInspectResponse
            {
                Config = new Hosting.DockerClient.ContainerConfig
                {
                    Labels = new Dictionary<string, string>
                    {
                        ["citadel.backup-helper"] = "true",
                        ["citadel.platform-id"] = "platform-1"
                    }
                }
            }));
        fixture.ContainerService
            .Setup(service => service.ExecBinaryAsync(
                It.Is<BinaryExecCommand>(request =>
                    request.ContainerId == "backup-helper-1"
                    && request.Command.SequenceEqual(new[] { "restic", "backup", "--json", "/source" })),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success(new BinaryExecSession
            {
                Output = ReadBinaryChunksAsync(),
                GetExitCodeAsync = _ => Task.FromResult<int?>(0),
                CleanupAsync = () => ValueTask.CompletedTask
            }));
        var request = new ExecBinaryRequest
        {
            ContainerId = "backup-helper-1",
            Cmd = { "restic", "backup", "--json", "/source" },
            Env =
            {
                ["RESTIC_REPOSITORY"] = "s3:http://storage/bucket",
                ["RESTIC_PASSWORD"] = "password",
                ["AWS_ACCESS_KEY_ID"] = "access",
                ["AWS_SECRET_ACCESS_KEY"] = "secret"
            },
            AttachStdout = true,
            AttachStderr = true
        };
        var outgoing = Channel.CreateUnbounded<AgentEnvelope>();

        await fixture.Dispatcher.DispatchAsync(
            CreateCommand(EdgeCommandKind.ContainerExecBinary, request),
            "session-1",
            outgoing.Writer,
            Channel.CreateUnbounded<StreamInput>().Reader,
            TestContext.Current.CancellationToken);

        Assert.NotNull((await ReadEnvelopeAsync(outgoing.Reader)).CommandOutput);
        Assert.NotNull((await ReadEnvelopeAsync(outgoing.Reader)).CommandOutput);
        Assert.NotNull((await ReadEnvelopeAsync(outgoing.Reader)).CommandOutput);
        Assert.NotNull((await ReadEnvelopeAsync(outgoing.Reader)).CommandCompleted);
        fixture.ContainerService.Verify(
            service => service.ExecBinaryAsync(It.IsAny<BinaryExecCommand>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task DispatchAsync_SwarmNodeProfile_ShouldCreateOwnedBackupRestoreVolume()
    {
        var fixture = CreateFixture("swarm-node");
        var restoreRunId = Guid.CreateVersion7();
        var request = new CreateVolumeRequest
        {
            Name = "restored-data",
            Driver = "local",
            Labels =
            {
                ["citadel.backup.restoreRunId"] = restoreRunId.ToString(),
                ["citadel.platform-id"] = "platform-1"
            }
        };
        fixture.VolumeService
            .Setup(service => service.CreateAsync(
                It.Is<CreateVolumeCommand>(value =>
                    value.Name == "restored-data"
                    && value.Driver == "local"
                    && value.Labels["citadel.backup.restoreRunId"] == restoreRunId.ToString()),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success(CreateRestoreVolume(restoreRunId)));
        var outgoing = Channel.CreateUnbounded<AgentEnvelope>();

        await fixture.Dispatcher.DispatchAsync(
            CreateCommand(EdgeCommandKind.VolumeCreate, request),
            "session-1",
            outgoing.Writer,
            Channel.CreateUnbounded<StreamInput>().Reader,
            TestContext.Current.CancellationToken);

        Assert.NotNull((await ReadEnvelopeAsync(outgoing.Reader)).CommandOutput);
        Assert.NotNull((await ReadEnvelopeAsync(outgoing.Reader)).CommandCompleted);
        fixture.VolumeService.Verify(
            service => service.CreateAsync(It.IsAny<CreateVolumeCommand>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task DispatchAsync_SwarmNodeProfile_ShouldDeleteOnlyUnusedOwnedBackupRestoreVolume()
    {
        var fixture = CreateFixture("swarm-node");
        var restoreRunId = Guid.CreateVersion7();
        fixture.VolumeService
            .Setup(service => service.InspectAsync("restored-data", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success(CreateRestoreVolume(restoreRunId)));
        fixture.VolumeService
            .Setup(service => service.DeleteAsync(
                It.Is<DeleteVolumeCommand>(value =>
                    value.Names.SequenceEqual(new[] { "restored-data" })
                    && !value.Force),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success(new DeleteVolumeResult()));
        var outgoing = Channel.CreateUnbounded<AgentEnvelope>();

        await fixture.Dispatcher.DispatchAsync(
            CreateCommand(
                EdgeCommandKind.VolumeDelete,
                new RemoveVolumeRequest { Names = { "restored-data" }, Force = false }),
            "session-1",
            outgoing.Writer,
            Channel.CreateUnbounded<StreamInput>().Reader,
            TestContext.Current.CancellationToken);

        Assert.NotNull((await ReadEnvelopeAsync(outgoing.Reader)).CommandCompleted);
        fixture.VolumeService.Verify(
            service => service.DeleteAsync(It.IsAny<DeleteVolumeCommand>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task DispatchAsync_SwarmNodeProfile_ShouldRejectUnownedVolumeDeletion()
    {
        var fixture = CreateFixture("swarm-node");
        fixture.VolumeService
            .Setup(service => service.InspectAsync("user-data", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success(CreateRestoreVolume(Guid.CreateVersion7()) with
            {
                Name = "user-data",
                Labels = new Dictionary<string, string>()
            }));
        var outgoing = Channel.CreateUnbounded<AgentEnvelope>();

        await fixture.Dispatcher.DispatchAsync(
            CreateCommand(
                EdgeCommandKind.VolumeDelete,
                new RemoveVolumeRequest { Names = { "user-data" }, Force = false }),
            "session-1",
            outgoing.Writer,
            Channel.CreateUnbounded<StreamInput>().Reader,
            TestContext.Current.CancellationToken);

        Assert.NotNull((await ReadEnvelopeAsync(outgoing.Reader)).CommandFailed);
        fixture.VolumeService.Verify(
            service => service.DeleteAsync(It.IsAny<DeleteVolumeCommand>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task DispatchAsync_SwarmNodeProfile_ShouldExecOnlyConstrainedVolumeHelperCommand()
    {
        var fixture = CreateFixture("swarm-node");
        fixture.ContainerService
            .Setup(service => service.InspectAsync("helper-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success(new ContainerInspectResponse
            {
                Config = new Hosting.DockerClient.ContainerConfig
                {
                    Labels = new Dictionary<string, string>
                    {
                        ["citadel.volume-browser"] = "true"
                    }
                }
            }));
        fixture.ContainerService
            .Setup(service => service.ExecBinaryAsync(
                It.Is<BinaryExecCommand>(request =>
                    request.ContainerId == "helper-1"
                    && request.Command.SequenceEqual(new[]
                    {
                        "/app/Citadel.Agent.VolumeHelper",
                        "volume-helper",
                        "inspect",
                        "--root",
                        "/data",
                        "--path",
                        "/"
                    })),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success(new BinaryExecSession
            {
                Output = ReadBinaryChunksAsync(),
                GetExitCodeAsync = _ => Task.FromResult<int?>(0),
                CleanupAsync = () => ValueTask.CompletedTask
            }));
        var request = new ExecBinaryRequest
        {
            ContainerId = "helper-1",
            Cmd =
            {
                "/app/Citadel.Agent.VolumeHelper",
                "volume-helper",
                "inspect",
                "--root",
                "/data",
                "--path",
                "/"
            },
            AttachStdout = true,
            AttachStderr = true
        };
        var outgoing = Channel.CreateUnbounded<AgentEnvelope>();

        await fixture.Dispatcher.DispatchAsync(
            CreateCommand(EdgeCommandKind.ContainerExecBinary, request),
            "session-1",
            outgoing.Writer,
            Channel.CreateUnbounded<StreamInput>().Reader,
            TestContext.Current.CancellationToken);

        Assert.NotNull((await ReadEnvelopeAsync(outgoing.Reader)).CommandOutput);
        Assert.NotNull((await ReadEnvelopeAsync(outgoing.Reader)).CommandOutput);
        Assert.NotNull((await ReadEnvelopeAsync(outgoing.Reader)).CommandOutput);
        Assert.NotNull((await ReadEnvelopeAsync(outgoing.Reader)).CommandCompleted);
        fixture.ContainerService.VerifyAll();
    }

    [Fact]
    public async Task DispatchAsync_ShouldListSwarmNodes()
    {
        var fixture = CreateFixture();
        var command = CreateCommand(
            EdgeCommandKind.SwarmNodeList,
            new ListSwarmNodesRequest { MaxItems = 17, IncludeTaskCounts = true });
        fixture.SwarmService
            .Setup(service => service.ListNodesAsync(It.IsAny<int>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success<IReadOnlyList<SwarmNodeResult>>(
            [
                CreateSwarmNode("node-1", "manager-1")
            ]));
        var outgoing = Channel.CreateUnbounded<AgentEnvelope>();
        var input = Channel.CreateUnbounded<StreamInput>();

        await fixture.Dispatcher.DispatchAsync(
            command,
            "session-1",
            outgoing.Writer,
            input.Reader,
            CancellationToken.None);

        var output = await ReadEnvelopeAsync(outgoing.Reader);
        var completed = await ReadEnvelopeAsync(outgoing.Reader);
        var response = ListSwarmNodesResponse.Parser.ParseFrom(output.CommandOutput.Payload);
        var node = Assert.Single(response.Nodes);
        Assert.Equal("node-1", node.Id);
        Assert.Equal("manager-1", node.Hostname);
        Assert.Equal("west", node.Labels["zone"]);
        Assert.NotNull(completed.CommandCompleted);
        fixture.SwarmService.Verify(
            service => service.ListNodesAsync(17, true, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task DispatchAsync_ShouldInspectSwarmNode()
    {
        var fixture = CreateFixture();
        var command = CreateCommand(
            EdgeCommandKind.SwarmNodeInspect,
            new InspectSwarmNodeRequest { NodeId = "node-1" });
        fixture.SwarmService
            .Setup(service => service.InspectNodeAsync("node-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success(CreateSwarmNode("node-1", "manager-1")));
        var outgoing = Channel.CreateUnbounded<AgentEnvelope>();
        var input = Channel.CreateUnbounded<StreamInput>();

        await fixture.Dispatcher.DispatchAsync(
            command,
            "session-1",
            outgoing.Writer,
            input.Reader,
            CancellationToken.None);

        var output = await ReadEnvelopeAsync(outgoing.Reader);
        var completed = await ReadEnvelopeAsync(outgoing.Reader);
        var node = SwarmNodeMessage.Parser.ParseFrom(output.CommandOutput.Payload);
        Assert.Equal("node-1", node.Id);
        Assert.NotNull(completed.CommandCompleted);
    }

    [Fact]
    public async Task DispatchAsync_ShouldUpdateSwarmNode()
    {
        var fixture = CreateFixture();
        var request = new UpdateSwarmNodeRequest
        {
            NodeId = "node-1",
            VersionIndex = 8,
            Availability = "Drain",
            Labels = { ["zone"] = "maintenance" }
        };
        fixture.SwarmService
            .Setup(service => service.UpdateNodeAsync(
                It.Is<UpdateSwarmNodeCommand>(command =>
                    command.NodeId == "node-1"
                    && command.VersionIndex == 8
                    && command.Availability == "Drain"
                    && command.Labels["zone"] == "maintenance"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());
        var outgoing = Channel.CreateUnbounded<AgentEnvelope>();

        await fixture.Dispatcher.DispatchAsync(
            CreateCommand(EdgeCommandKind.SwarmNodeUpdate, request),
            "session-1",
            outgoing.Writer,
            Channel.CreateUnbounded<StreamInput>().Reader,
            TestContext.Current.CancellationToken);

        Assert.NotNull((await ReadEnvelopeAsync(outgoing.Reader)).CommandCompleted);
        fixture.SwarmService.Verify(service => service.UpdateNodeAsync(
            It.IsAny<UpdateSwarmNodeCommand>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DispatchAsync_ShouldRouteManagedSwarmServiceUpdateOnce()
    {
        var fixture = CreateFixture();
        var operationId = Guid.CreateVersion7();
        var request = new UpdateManagedSwarmServiceRequest
        {
            OperationId = operationId.ToString("D"),
            ServiceId = "service-1",
            VersionIndex = 7,
            Spec = new SwarmServiceMutationSpecMessage
            {
                Image = "nginx@sha256:applied",
                SchedulingMode = "Replicated",
                Replicas = 4
            }
        };
        request.Labels["com.citadel.operation-id"] = operationId.ToString("D");
        var command = CreateCommand(EdgeCommandKind.SwarmServiceUpdate, request);
        fixture.SwarmService
            .Setup(service => service.UpdateServiceAsync(
                It.Is<UpdateSwarmServiceCommand>(value =>
                    value.OperationId == operationId
                    && value.ServiceId == "service-1"
                    && value.VersionIndex == 7
                    && value.Spec.Replicas == 4),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success(new SwarmServiceMutationResult(null, ["accepted warning"])));
        var outgoing = Channel.CreateUnbounded<AgentEnvelope>();

        await fixture.Dispatcher.DispatchAsync(
            command,
            "session-1",
            outgoing.Writer,
            Channel.CreateUnbounded<StreamInput>().Reader,
            TestContext.Current.CancellationToken);

        var output = await ReadEnvelopeAsync(outgoing.Reader);
        var completed = await ReadEnvelopeAsync(outgoing.Reader);
        var response = SwarmServiceMutationResponse.Parser.ParseFrom(output.CommandOutput.Payload);
        Assert.Equal("accepted warning", Assert.Single(response.Warnings));
        Assert.NotNull(completed.CommandCompleted);
        fixture.SwarmService.Verify(service => service.UpdateServiceAsync(
            It.IsAny<UpdateSwarmServiceCommand>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DispatchAsync_ShouldReturnSwarmConfigData()
    {
        var fixture = CreateFixture();
        var command = CreateCommand(
            EdgeCommandKind.SwarmConfigData,
            new InspectSwarmConfigRequest { ConfigId = "config-1" });
        fixture.SwarmService
            .Setup(service => service.GetConfigDataAsync("config-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success("setting=true\n"u8.ToArray()));
        var outgoing = Channel.CreateUnbounded<AgentEnvelope>();

        await fixture.Dispatcher.DispatchAsync(
            command,
            "session-1",
            outgoing.Writer,
            Channel.CreateUnbounded<StreamInput>().Reader,
            TestContext.Current.CancellationToken);

        var output = await ReadEnvelopeAsync(outgoing.Reader);
        var completed = await ReadEnvelopeAsync(outgoing.Reader);
        var response = SwarmConfigDataResponse.Parser.ParseFrom(output.CommandOutput.Payload);
        Assert.Equal("setting=true\n", response.Data.ToStringUtf8());
        Assert.NotNull(completed.CommandCompleted);
        fixture.SwarmService.Verify(
            service => service.GetConfigDataAsync("config-1", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task DispatchAsync_ShouldRouteEverySwarmInventoryList()
    {
        var fixture = CreateFixture();
        fixture.SwarmService.Setup(service => service.ListServicesAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success<IReadOnlyList<SwarmServiceResult>>([]));
        fixture.SwarmService.Setup(service => service.ListTasksAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success<IReadOnlyList<SwarmTaskResult>>([]));
        fixture.SwarmService.Setup(service => service.ListNetworksAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success<IReadOnlyList<SwarmNetworkResult>>([]));
        fixture.SwarmService.Setup(service => service.ListSecretsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success<IReadOnlyList<SwarmSecretResult>>([]));
        fixture.SwarmService.Setup(service => service.ListConfigsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success<IReadOnlyList<SwarmConfigResult>>([]));
        var commands = new (EdgeCommandKind Kind, IMessage Request)[]
        {
            (EdgeCommandKind.SwarmServiceList, new ListSwarmServicesRequest()),
            (EdgeCommandKind.SwarmTaskList, new ListSwarmTasksRequest()),
            (EdgeCommandKind.SwarmNetworkList, new ListSwarmNetworksRequest()),
            (EdgeCommandKind.SwarmSecretList, new ListSwarmSecretsRequest()),
            (EdgeCommandKind.SwarmConfigList, new ListSwarmConfigsRequest())
        };

        foreach (var (kind, request) in commands)
        {
            var outgoing = Channel.CreateUnbounded<AgentEnvelope>();
            var input = Channel.CreateUnbounded<StreamInput>();

            await fixture.Dispatcher.DispatchAsync(
                CreateCommand(kind, request),
                "session-1",
                outgoing.Writer,
                input.Reader,
                CancellationToken.None);

            Assert.NotNull((await ReadEnvelopeAsync(outgoing.Reader)).CommandOutput);
            Assert.NotNull((await ReadEnvelopeAsync(outgoing.Reader)).CommandCompleted);
        }

        fixture.SwarmService.Verify(service => service.ListServicesAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Once);
        fixture.SwarmService.Verify(service => service.ListTasksAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Once);
        fixture.SwarmService.Verify(service => service.ListNetworksAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Once);
        fixture.SwarmService.Verify(service => service.ListSecretsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Once);
        fixture.SwarmService.Verify(service => service.ListConfigsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Once);
        Assert.Null(SwarmSecretMessage.Descriptor.FindFieldByName("data"));
    }

    [Fact]
    public async Task DispatchAsync_ShouldRouteSwarmSecretAndConfigMutations()
    {
        var fixture = CreateFixture();
        fixture.SwarmService.Setup(service => service.CreateSecretAsync(
                It.IsAny<CreateSwarmSecretCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SwarmResourceCreateResult("secret-1"));
        fixture.SwarmService.Setup(service => service.UpdateSecretLabelsAsync(
                It.IsAny<UpdateSwarmSecretLabelsCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());
        fixture.SwarmService.Setup(service => service.DeleteSecretAsync(
                It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());
        fixture.SwarmService.Setup(service => service.CreateConfigAsync(
                It.IsAny<CreateSwarmConfigCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SwarmResourceCreateResult("config-1"));
        fixture.SwarmService.Setup(service => service.UpdateConfigLabelsAsync(
                It.IsAny<UpdateSwarmConfigLabelsCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());
        fixture.SwarmService.Setup(service => service.DeleteConfigAsync(
                It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());

        var commands = new (EdgeCommandKind Kind, IMessage Request)[]
        {
            (EdgeCommandKind.SwarmSecretCreate, new CreateSwarmSecretRequest
            {
                Name = "database-password",
                Data = ByteString.CopyFromUtf8("sensitive"),
                Labels = { ["team"] = "ops" }
            }),
            (EdgeCommandKind.SwarmSecretUpdate, new UpdateSwarmResourceLabelsRequest
            {
                ResourceId = "secret-1",
                VersionIndex = 7,
                Labels = { ["team"] = "platform" }
            }),
            (EdgeCommandKind.SwarmSecretDelete, new DeleteSwarmSecretRequest { SecretId = "secret-1" }),
            (EdgeCommandKind.SwarmConfigCreate, new CreateSwarmConfigRequest
            {
                Name = "application-config",
                Data = ByteString.CopyFromUtf8("setting=true")
            }),
            (EdgeCommandKind.SwarmConfigUpdate, new UpdateSwarmResourceLabelsRequest
            {
                ResourceId = "config-1",
                VersionIndex = 9,
                Labels = { ["team"] = "platform" }
            }),
            (EdgeCommandKind.SwarmConfigDelete, new DeleteSwarmConfigRequest { ConfigId = "config-1" })
        };

        foreach (var (kind, request) in commands)
        {
            var outgoing = Channel.CreateUnbounded<AgentEnvelope>();
            await fixture.Dispatcher.DispatchAsync(
                CreateCommand(kind, request),
                "session-1",
                outgoing.Writer,
                Channel.CreateUnbounded<StreamInput>().Reader,
                TestContext.Current.CancellationToken);

            var response = await ReadEnvelopeAsync(outgoing.Reader);
            if (response.CommandOutput is not null)
                response = await ReadEnvelopeAsync(outgoing.Reader);
            Assert.True(
                response.CommandCompleted is not null,
                response.CommandFailed?.Message ?? $"{kind} returned no completion envelope.");
        }

        fixture.SwarmService.Verify(service => service.CreateSecretAsync(
            It.Is<CreateSwarmSecretCommand>(command =>
                command.Name == "database-password"
                && Encoding.UTF8.GetString(command.Data) == "sensitive"
                && command.Labels["team"] == "ops"),
            It.IsAny<CancellationToken>()), Times.Once);
        fixture.SwarmService.Verify(service => service.UpdateSecretLabelsAsync(
            It.Is<UpdateSwarmSecretLabelsCommand>(command =>
                command.SecretId == "secret-1" && command.VersionIndex == 7),
            It.IsAny<CancellationToken>()), Times.Once);
        fixture.SwarmService.Verify(service => service.DeleteSecretAsync(
            "secret-1", It.IsAny<CancellationToken>()), Times.Once);
        fixture.SwarmService.Verify(service => service.CreateConfigAsync(
            It.Is<CreateSwarmConfigCommand>(command =>
                command.Name == "application-config"
                && Encoding.UTF8.GetString(command.Data) == "setting=true"),
            It.IsAny<CancellationToken>()), Times.Once);
        fixture.SwarmService.Verify(service => service.UpdateConfigLabelsAsync(
            It.Is<UpdateSwarmConfigLabelsCommand>(command =>
                command.ConfigId == "config-1" && command.VersionIndex == 9),
            It.IsAny<CancellationToken>()), Times.Once);
        fixture.SwarmService.Verify(service => service.DeleteConfigAsync(
            "config-1", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DispatchAsync_ShouldRouteBoundedSwarmServiceAndTaskLogs()
    {
        var fixture = CreateFixture();
        fixture.SwarmService
            .Setup(service => service.GetServiceLogsAsync("service-1", 25, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success(new SwarmLogsResult(["service output"], false)));
        fixture.SwarmService
            .Setup(service => service.GetTaskLogsAsync("task-1", 12, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success(new SwarmLogsResult(["task output"], true)));

        var serviceOutgoing = Channel.CreateUnbounded<AgentEnvelope>();
        await fixture.Dispatcher.DispatchAsync(
            CreateCommand(
                EdgeCommandKind.SwarmServiceLogs,
                new SwarmLogsRequest { ResourceId = "service-1", Tail = 25 }),
            "session-1",
            serviceOutgoing.Writer,
            Channel.CreateUnbounded<StreamInput>().Reader,
            TestContext.Current.CancellationToken);
        var serviceResponse = SwarmLogsResponse.Parser.ParseFrom(
            (await ReadEnvelopeAsync(serviceOutgoing.Reader)).CommandOutput.Payload);
        Assert.Equal("service output", Assert.Single(serviceResponse.Lines));
        Assert.NotNull((await ReadEnvelopeAsync(serviceOutgoing.Reader)).CommandCompleted);

        var taskOutgoing = Channel.CreateUnbounded<AgentEnvelope>();
        await fixture.Dispatcher.DispatchAsync(
            CreateCommand(
                EdgeCommandKind.SwarmTaskLogs,
                new SwarmLogsRequest { ResourceId = "task-1", Tail = 12 }),
            "session-1",
            taskOutgoing.Writer,
            Channel.CreateUnbounded<StreamInput>().Reader,
            TestContext.Current.CancellationToken);
        var taskResponse = SwarmLogsResponse.Parser.ParseFrom(
            (await ReadEnvelopeAsync(taskOutgoing.Reader)).CommandOutput.Payload);
        Assert.Equal("task output", Assert.Single(taskResponse.Lines));
        Assert.True(taskResponse.Truncated);
        Assert.NotNull((await ReadEnvelopeAsync(taskOutgoing.Reader)).CommandCompleted);

        fixture.SwarmService.Verify(
            service => service.GetServiceLogsAsync("service-1", 25, It.IsAny<CancellationToken>()),
            Times.Once);
        fixture.SwarmService.Verify(
            service => service.GetTaskLogsAsync("task-1", 12, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task DispatchAsync_ShouldForwardSwarmIdentityForPlatformInfo()
    {
        var fixture = CreateFixture();
        var command = CreateCommand(
            EdgeCommandKind.PlatformGetInfo,
            new Google.Protobuf.WellKnownTypes.Empty());
        var clusterCreatedAt = new DateTimeOffset(2026, 8, 3, 12, 0, 0, TimeSpan.Zero);
        fixture.PlatformService
            .Setup(service => service.GetPlatformInfo(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success(new PlatformInfoResult(
                Id: "daemon",
                CreatedAt: 0,
                NetworkCount: 1,
                VolumeCount: 2,
                AgentVersion: "1.0",
                ImageCount: 3,
                Driver: "overlay2",
                OperatingSystem: "linux",
                OsVersion: "1",
                OsType: "linux",
                Architecture: "amd64",
                CpuCount: 4,
                MemoryTotal: 5,
                ServerVersion: "28.0.0",
                ApiVersion: "1.49",
                MinimumApiVersion: "1.41",
                SwarmInfo: new SwarmInfoResult(
                    NodeId: "node",
                    NodeAddress: "10.0.0.1",
                    LocalNodeState: "Active",
                    ControlAvailable: true,
                    Error: null,
                    RemoteManagers: [],
                    Nodes: 1,
                    Managers: 1,
                    ClusterId: "cluster",
                    ClusterCreatedAt: clusterCreatedAt,
                    ServiceCount: 4,
                    RunningTaskCount: 7))));

        var outgoing = Channel.CreateUnbounded<AgentEnvelope>();
        var input = Channel.CreateUnbounded<StreamInput>();

        await fixture.Dispatcher.DispatchAsync(
            command,
            "session-1",
            outgoing.Writer,
            input.Reader,
            CancellationToken.None);

        var output = await ReadEnvelopeAsync(outgoing.Reader);
        var completed = await ReadEnvelopeAsync(outgoing.Reader);
        var response = PlatformInfoResponse.Parser.ParseFrom(output.CommandOutput.Payload);

        Assert.Equal("1.49", response.ApiVersion);
        Assert.Equal("1.41", response.MinimumApiVersion);
        Assert.Equal("cluster", response.SwarmInfo.ClusterID);
        Assert.Equal(clusterCreatedAt, response.SwarmInfo.ClusterCreatedAt.ToDateTimeOffset());
        Assert.Equal(4, response.SwarmInfo.ServiceCount);
        Assert.Equal(7, response.SwarmInfo.RunningTaskCount);
        Assert.NotNull(completed.CommandCompleted);
    }

    [Fact]
    public async Task DispatchAsync_ShouldMapContainerListCommandAndWriteOutputThenCompleted()
    {
        var fixture = CreateFixture();
        var command = CreateCommand(
            EdgeCommandKind.ContainerList,
            new ListContainersRequest
            {
                All = true,
                Limit = 10,
                Size = true,
                Filters =
                {
                    ["label"] = new OptionChain
                    {
                        Options = { ["com.citadel.test"] = true }
                    }
                }
            });

        fixture.ContainerService
            .Setup(service => service.ListContainersAsync(
                It.Is<ListContainersCommand>(request =>
                    request.All == true &&
                    request.Limit == 10 &&
                    request.Size == true &&
                    request.Filters != null &&
                    request.Filters["label"]["com.citadel.test"]),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success<IReadOnlyDictionary<string, ContainerResult>>(
                new Dictionary<string, ContainerResult>
                {
                    ["container-1"] = new(
                        Id: "container-1",
                        Name: "web",
                        Image: "nginx:latest",
                        ImageID: "sha256:image",
                        State: ContainerSummaryState.Running,
                        ContainerStat: new ContainerStatResult(
                            MemoryLimit: 100,
                            MemoryActive: 20,
                            MemoryCache: 3,
                            CpuUsage: 12.5,
                            RxBytes: 42,
                            TxBytes: 7))
                }));

        var outgoing = Channel.CreateUnbounded<AgentEnvelope>();
        var input = Channel.CreateUnbounded<StreamInput>();

        await fixture.Dispatcher.DispatchAsync(command, "session-1", outgoing.Writer, input.Reader, CancellationToken.None);

        var output = await ReadEnvelopeAsync(outgoing.Reader);
        var completed = await ReadEnvelopeAsync(outgoing.Reader);
        var response = ListContainersResponse.Parser.ParseFrom(output.CommandOutput.Payload);

        Assert.Equal("session-1", output.SessionId);
        Assert.Equal(command.CommandId, output.CommandId);
        Assert.NotNull(output.CommandOutput);
        Assert.True(response.Containers.ContainsKey("container-1"));
        Assert.Equal("container-1", response.Containers["container-1"].Id);
        Assert.Equal("web", response.Containers["container-1"].Name);
        Assert.Equal(ContainerStateType.Running, response.Containers["container-1"].State);
        Assert.Equal(command.CommandId, completed.CommandId);
        Assert.NotNull(completed.CommandCompleted);
    }

    [Fact]
    public async Task DispatchAsync_ShouldMapPlatformPruneCommandAndWriteOutputThenCompleted()
    {
        var fixture = CreateFixture();
        var command = CreateCommand(
            EdgeCommandKind.PlatformPrune,
            new PruneRequest { Resource = PruneResource.Image });

        fixture.PlatformService
            .Setup(service => service.PruneAsync(
                DockerPruneResource.Image,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success(new PlatformPruneResult(
                DockerPruneResource.Image,
                SpaceReclaimed: 4096,
                VolumesDeleted: [],
                NetworksDeleted: [],
                ImagesDeleted: ["sha256:layer"],
                BuildCacheDeleted: [])));

        var outgoing = Channel.CreateUnbounded<AgentEnvelope>();
        var input = Channel.CreateUnbounded<StreamInput>();

        await fixture.Dispatcher.DispatchAsync(command, "session-1", outgoing.Writer, input.Reader, CancellationToken.None);

        var output = await ReadEnvelopeAsync(outgoing.Reader);
        var completed = await ReadEnvelopeAsync(outgoing.Reader);
        var response = PruneResponse.Parser.ParseFrom(output.CommandOutput.Payload);

        Assert.Equal(command.CommandId, output.CommandId);
        Assert.NotNull(output.CommandOutput);
        Assert.Equal(PruneResource.Image, response.Resource);
        Assert.Equal(4096, response.SpaceReclaimed);
        Assert.Equal("sha256:layer", Assert.Single(response.ImagesDeleted));
        Assert.Equal(command.CommandId, completed.CommandId);
        Assert.NotNull(completed.CommandCompleted);
    }

    [Fact]
    public async Task DispatchAsync_ShouldStreamImageBuildOutput()
    {
        var fixture = CreateFixture();
        BuildImageStreamCommand? captured = null;
        var command = CreateCommand(
            EdgeCommandKind.ImageBuildStream,
            new BuildImageRequest
            {
                ContextDirectory = "/work/repo",
                DockerfilePath = "/work/repo/Dockerfile",
                Target = "runtime",
                RegistryAuth = "auth",
                RegistryHost = "registry.example.com",
                TimeoutSeconds = 120,
                MaxLineBytes = 4096,
                ContextArchive = ByteString.CopyFromUtf8("tar-bytes"),
                DockerfileArchivePath = "Dockerfile",
                Tags = { "registry.example.com/app:test" },
                BuildArgs = { ["VERSION"] = "1.0.0" },
                BuildSecrets = { new Citadel.Images.V1.BuildImageSecret { Id = "npmrc", Value = "registry-token" } }
            });

        fixture.ImageService
            .Setup(service => service.StreamBuildImage(
                It.IsAny<BuildImageStreamCommand>(),
                It.IsAny<CancellationToken>()))
            .Callback<BuildImageStreamCommand, CancellationToken>((request, _) => captured = request)
            .Returns(ReadJsonMessagesAsync(new JSONMessage
            {
                Stream = "Step 1/1 : FROM scratch",
                Status = "building",
                ID = "step-1"
            }));

        var outgoing = Channel.CreateUnbounded<AgentEnvelope>();
        var input = Channel.CreateUnbounded<StreamInput>();

        await fixture.Dispatcher.DispatchAsync(command, "session-1", outgoing.Writer, input.Reader, CancellationToken.None);

        var output = await ReadEnvelopeAsync(outgoing.Reader);
        var completed = await ReadEnvelopeAsync(outgoing.Reader);
        var response = ImageBuildResponse.Parser.ParseFrom(output.CommandOutput.Payload);

        Assert.NotNull(captured);
        Assert.Equal("/work/repo", captured.ContextDirectory);
        Assert.Equal("/work/repo/Dockerfile", captured.DockerfilePath);
        Assert.Equal("runtime", captured.Target);
        Assert.Equal("auth", captured.RegistryAuth);
        Assert.Equal("registry.example.com", captured.RegistryHost);
        Assert.Equal(TimeSpan.FromSeconds(120), captured.Timeout);
        Assert.Equal(4096, captured.MaxLineBytes);
        Assert.Equal("tar-bytes", Encoding.UTF8.GetString(captured.ContextArchive!));
        Assert.Equal("Dockerfile", captured.DockerfileArchivePath);
        Assert.Equal("registry.example.com/app:test", Assert.Single(captured.Tags));
        Assert.Equal("1.0.0", captured.BuildArgs["VERSION"]);
        var secret = Assert.Single(captured.Secrets!);
        Assert.Equal("npmrc", secret.Id);
        Assert.Equal("registry-token", secret.Value);
        Assert.Equal("Step 1/1 : FROM scratch", response.Stream);
        Assert.Equal("building", response.Status);
        Assert.Equal("step-1", response.Id);
        Assert.NotNull(completed.CommandCompleted);
    }

    [Fact]
    public async Task DispatchAsync_ShouldStreamImagePushOutput()
    {
        var fixture = CreateFixture();
        PushImageStreamCommand? captured = null;
        var command = CreateCommand(
            EdgeCommandKind.ImagePushStream,
            new PushImageRequest
            {
                ImageReference = "registry.example.com/app:test",
                RegistryAuth = "auth"
            });

        fixture.ImageService
            .Setup(service => service.StreamPushImage(
                It.IsAny<PushImageStreamCommand>(),
                It.IsAny<CancellationToken>()))
            .Callback<PushImageStreamCommand, CancellationToken>((request, _) => captured = request)
            .Returns(ReadJsonMessagesAsync(new JSONMessage
            {
                Status = "pushed",
                ProgressMessage = "done"
            }));

        var outgoing = Channel.CreateUnbounded<AgentEnvelope>();
        var input = Channel.CreateUnbounded<StreamInput>();

        await fixture.Dispatcher.DispatchAsync(command, "session-1", outgoing.Writer, input.Reader, CancellationToken.None);

        var output = await ReadEnvelopeAsync(outgoing.Reader);
        var completed = await ReadEnvelopeAsync(outgoing.Reader);
        var response = ImageBuildResponse.Parser.ParseFrom(output.CommandOutput.Payload);

        Assert.NotNull(captured);
        Assert.Equal("registry.example.com/app:test", captured.ImageReference);
        Assert.Equal("auth", captured.RegistryAuth);
        Assert.Equal("pushed", response.Status);
        Assert.Equal("done", response.ProgressMessage);
        Assert.NotNull(completed.CommandCompleted);
    }

    [Fact]
    public async Task DispatchAsync_ShouldCheckImageBuildHostAndWriteOutputThenCompleted()
    {
        var fixture = CreateFixture();
        var command = CreateCommand(EdgeCommandKind.ImageCheckBuildHost, new Google.Protobuf.WellKnownTypes.Empty());
        fixture.ImageService
            .Setup(service => service.CheckBuildHostAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success(new BuildHostCheckResult(
                Available: true,
                DockerVersion: "28.0.0",
                ApiVersion: "1.49",
                OperatingSystem: "linux",
                Architecture: "amd64",
                BuildKitVersion: "v0.20.2")));

        var outgoing = Channel.CreateUnbounded<AgentEnvelope>();
        var input = Channel.CreateUnbounded<StreamInput>();

        await fixture.Dispatcher.DispatchAsync(command, "session-1", outgoing.Writer, input.Reader, CancellationToken.None);

        var output = await ReadEnvelopeAsync(outgoing.Reader);
        var completed = await ReadEnvelopeAsync(outgoing.Reader);
        var response = CheckBuildHostResponse.Parser.ParseFrom(output.CommandOutput.Payload);

        Assert.Equal(command.CommandId, output.CommandId);
        Assert.True(response.Available);
        Assert.Equal("28.0.0", response.DockerVersion);
        Assert.Equal("1.49", response.ApiVersion);
        Assert.Equal("linux", response.OperatingSystem);
        Assert.Equal("amd64", response.Architecture);
        Assert.Equal("v0.20.2", response.BuildKitVersion);
        Assert.NotNull(completed.CommandCompleted);
    }

    [Fact]
    public async Task DispatchAsync_ShouldWriteFailure_ForUnsupportedCommand()
    {
        var fixture = CreateFixture();
        var command = CreateCommand(EdgeCommandKind.Unspecified, ByteString.Empty);
        var outgoing = Channel.CreateUnbounded<AgentEnvelope>();
        var input = Channel.CreateUnbounded<StreamInput>();

        await fixture.Dispatcher.DispatchAsync(command, "session-1", outgoing.Writer, input.Reader, CancellationToken.None);

        var failed = await ReadEnvelopeAsync(outgoing.Reader);

        Assert.Equal(command.CommandId, failed.CommandId);
        Assert.NotNull(failed.CommandFailed);
        Assert.Equal("command_failed", failed.CommandFailed.Code);
        Assert.Contains("not supported", failed.CommandFailed.Message);
    }

    [Fact]
    public async Task DispatchAsync_ShouldPumpExecInputAndOutput()
    {
        var fixture = CreateFixture();
        var execSession = new TestExecSession();
        var command = CreateCommand(
            EdgeCommandKind.ContainerExec,
            new ExecClientMessage
            {
                Open = new ExecOpen
                {
                    ContainerId = "container-1",
                    Cmd = { "sh", "-lc", "echo ok" },
                    Tty = true
                }
            });

        fixture.ContainerService
            .Setup(service => service.ExecAsync(
                "container-1",
                It.Is<string[]>(cmd => cmd.SequenceEqual(new[] { "sh", "-lc", "echo ok" })),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success<IExecSession>(execSession));

        var outgoing = Channel.CreateUnbounded<AgentEnvelope>();
        var input = Channel.CreateUnbounded<StreamInput>();
        var dispatchTask = fixture.Dispatcher.DispatchAsync(command, "session-1", outgoing.Writer, input.Reader, TestContext.Current.CancellationToken);

        await input.Writer.WriteAsync(new StreamInput
        {
            Payload = ByteString.CopyFrom(new ExecClientMessage
            {
                Stdin = new ExecStdin { Data = ByteString.CopyFromUtf8("hello") }
            }.ToByteArray())
        }, TestContext.Current.CancellationToken);
        await input.Writer.WriteAsync(new StreamInput
        {
            Payload = ByteString.CopyFrom(new ExecClientMessage
            {
                Resize = new ExecResize { Cols = 120, Rows = 40 }
            }.ToByteArray())
        }, TestContext.Current.CancellationToken);

        await execSession.WaitForResizeAsync(TestContext.Current.CancellationToken);
        execSession.WriteOutput("ok");
        execSession.CompleteOutput();

        await dispatchTask.WaitAsync(TestContext.Current.CancellationToken);

        var output = await ReadEnvelopeAsync(outgoing.Reader);
        var completed = await ReadEnvelopeAsync(outgoing.Reader);
        var response = ExecServerMessage.Parser.ParseFrom(output.CommandOutput.Payload);

        Assert.Equal("hello", execSession.LastInput);
        Assert.Equal((120, 40), execSession.LastResize);
        Assert.True(execSession.Disposed);
        Assert.Equal("ok", response.Output.Data.ToStringUtf8());
        Assert.NotNull(completed.CommandCompleted);
    }

    [Fact]
    public async Task DispatchAsync_ShouldPumpBinaryExecOutputAndExit()
    {
        var fixture = CreateFixture();
        var disposed = false;
        var command = CreateCommand(
            EdgeCommandKind.ContainerExecBinary,
            new ExecBinaryRequest
            {
                ContainerId = "container-1",
                Cmd = { "volume-helper", "stream-file" },
                Env = { ["A"] = "B" },
                AttachStdout = true,
                AttachStderr = true
            });

        fixture.ContainerService
            .Setup(service => service.ExecBinaryAsync(
                It.Is<BinaryExecCommand>(request =>
                    request.ContainerId == "container-1" &&
                    request.Command.SequenceEqual(new[] { "volume-helper", "stream-file" }) &&
                    request.Environment != null &&
                    request.Environment["A"] == "B"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success(new BinaryExecSession
            {
                Output = ReadBinaryChunksAsync(),
                GetExitCodeAsync = _ => Task.FromResult<int?>(7),
                CleanupAsync = () =>
                {
                    disposed = true;
                    return ValueTask.CompletedTask;
                }
            }));

        var outgoing = Channel.CreateUnbounded<AgentEnvelope>();
        var input = Channel.CreateUnbounded<StreamInput>();

        await fixture.Dispatcher.DispatchAsync(command, "session-1", outgoing.Writer, input.Reader, CancellationToken.None);

        var stdout = ExecServerMessage.Parser.ParseFrom((await ReadEnvelopeAsync(outgoing.Reader)).CommandOutput.Payload);
        var stderr = ExecServerMessage.Parser.ParseFrom((await ReadEnvelopeAsync(outgoing.Reader)).CommandOutput.Payload);
        var exit = ExecServerMessage.Parser.ParseFrom((await ReadEnvelopeAsync(outgoing.Reader)).CommandOutput.Payload);
        var completed = await ReadEnvelopeAsync(outgoing.Reader);

        Assert.Equal(StreamType.Stdout, stdout.Output.Stream);
        Assert.Equal("out", stdout.Output.Data.ToStringUtf8());
        Assert.Equal(StreamType.Stderr, stderr.Output.Stream);
        Assert.Equal("err", stderr.Output.Data.ToStringUtf8());
        Assert.Equal(7, exit.Exit.ExitCode);
        Assert.True(disposed);
        Assert.NotNull(completed.CommandCompleted);
    }

    [Fact]
    public async Task DispatchAsync_ShouldStreamSwarmDaemonResourceEvent()
    {
        var fixture = CreateFixture();
        fixture.MonitorEventsService
            .Setup(value => value.StreamEvents(It.IsAny<CancellationToken>()))
            .Returns(ReadDaemonEventsAsync(new DaemonResourceResult
            {
                Type = Hosting.DockerClient.EventMessageType.Service,
                Action = "update",
                ResourceId = "service-1",
                Scope = Hosting.DockerClient.EventMessageScope.Swarm
            }));
        var command = CreateCommand(
            EdgeCommandKind.PlatformDaemonEventsStream,
            new Google.Protobuf.WellKnownTypes.Empty());
        var outgoing = Channel.CreateUnbounded<AgentEnvelope>();
        var input = Channel.CreateUnbounded<StreamInput>();

        await fixture.Dispatcher.DispatchAsync(
            command,
            "session-1",
            outgoing.Writer,
            input.Reader,
            TestContext.Current.CancellationToken);

        var daemonEvent = DaemonEventResponse.Parser.ParseFrom(
            (await ReadEnvelopeAsync(outgoing.Reader)).CommandOutput.Payload);
        var completed = await ReadEnvelopeAsync(outgoing.Reader);
        Assert.Equal(DaemonEventResponse.KindOneofCase.DaemonResourceEventResponse, daemonEvent.KindCase);
        Assert.Equal(Citadel.Platforms.V1.EventMessageType.Service, daemonEvent.DaemonResourceEventResponse.Type);
        Assert.Equal("update", daemonEvent.DaemonResourceEventResponse.Action);
        Assert.Equal("service-1", daemonEvent.DaemonResourceEventResponse.ResourceId);
        Assert.Equal(DaemonEventScope.SwarmScope, daemonEvent.Scope);
        Assert.NotNull(completed.CommandCompleted);
    }

    private static EdgeCommand CreateCommand(EdgeCommandKind kind, IMessage message)
        => CreateCommand(kind, message.ToByteString());

    private static EdgeCommand CreateCommand(EdgeCommandKind kind, ByteString payload)
        => new()
        {
            CommandId = Guid.CreateVersion7().ToString("D"),
            PlatformId = Guid.CreateVersion7().ToString("D"),
            Kind = kind,
            Payload = payload,
            PayloadSchemaVersion = 1,
            TimeoutMs = 30_000
        };

    private static async Task<AgentEnvelope> ReadEnvelopeAsync(ChannelReader<AgentEnvelope> reader)
    {
        var readTask = reader.ReadAsync(TestContext.Current.CancellationToken).AsTask();
        var completed = await Task.WhenAny(readTask, Task.Delay(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        Assert.Same(readTask, completed);
        return await readTask;
    }

    private static async IAsyncEnumerable<BinaryExecChunk> ReadBinaryChunksAsync()
    {
        yield return new BinaryExecChunk(BinaryExecStream.Stdout, Encoding.UTF8.GetBytes("out"));
        yield return new BinaryExecChunk(BinaryExecStream.Stderr, Encoding.UTF8.GetBytes("err"));
        await Task.CompletedTask;
    }

    private static async IAsyncEnumerable<JSONMessage> ReadJsonMessagesAsync(params JSONMessage[] messages)
    {
        foreach (var message in messages)
        {
            yield return message;
        }

        await Task.CompletedTask;
    }

    private static async IAsyncEnumerable<DaemonEventResult> ReadDaemonEventsAsync(
        params DaemonEventResult[] events)
    {
        foreach (var daemonEvent in events)
            yield return daemonEvent;

        await Task.CompletedTask;
    }

    private static VolumeResult CreateRestoreVolume(Guid restoreRunId) =>
        new(
            InUse: false,
            Name: "restored-data",
            Scope: "local",
            Driver: "local",
            CreatedAt: DateTimeOffset.UtcNow.ToString("O"),
            Mountpoint: "/var/lib/docker/volumes/restored-data/_data",
            UsageData: null,
            ClusterVolume: null,
            Containers: [],
            Status: new Dictionary<string, string>(),
            Labels: new Dictionary<string, string>
            {
                ["citadel.backup.restoreRunId"] = restoreRunId.ToString(),
                ["citadel.platform-id"] = "platform-1"
            },
            Options: new Dictionary<string, string>());

    private static DispatcherFixture CreateFixture(string profile = "edge-agent")
    {
        var platformService = new Mock<IPlatformService>();
        var monitorEventsService = new Mock<IMonitorEventsService>();
        var containerService = new Mock<IContainerService>();
        var imageService = new Mock<IImageService>();
        var volumeService = new Mock<IVolumeService>();
        var networkService = new Mock<INetworkService>();
        var stackService = new Mock<IStackService>();
        var swarmService = new Mock<ISwarmService>();
        var deploymentService = new Mock<IDeploymentService>();
        var dispatcher = new EdgeCommandDispatcher(
            platformService.Object,
            monitorEventsService.Object,
            containerService.Object,
            imageService.Object,
            volumeService.Object,
            networkService.Object,
            stackService.Object,
            swarmService.Object,
            deploymentService.Object,
            new EdgeAgentOptions(
                "https://core.example.test",
                "token",
                "agent.key",
                "agent.identity.json",
                profile,
                null,
                PlatformId: "platform-1"),
            NullLogger<EdgeCommandDispatcher>.Instance);

        return new DispatcherFixture(
            dispatcher,
            platformService,
            monitorEventsService,
            containerService,
            imageService,
            volumeService,
            networkService,
            stackService,
            swarmService,
            deploymentService);
    }

    private sealed record DispatcherFixture(
        EdgeCommandDispatcher Dispatcher,
        Mock<IPlatformService> PlatformService,
        Mock<IMonitorEventsService> MonitorEventsService,
        Mock<IContainerService> ContainerService,
        Mock<IImageService> ImageService,
        Mock<IVolumeService> VolumeService,
        Mock<INetworkService> NetworkService,
        Mock<IStackService> StackService,
        Mock<ISwarmService> SwarmService,
        Mock<IDeploymentService> DeploymentService);

    private static SwarmNodeResult CreateSwarmNode(string id, string hostname) =>
        new(
            id,
            1,
            hostname,
            "Manager",
            true,
            "Reachable",
            "Ready",
            null,
            "Active",
            "28.0",
            "linux",
            "x86_64",
            "10.0.0.1",
            new Dictionary<string, string> { ["zone"] = "west" },
            1,
            1,
            null,
            null);

    private sealed class TestExecSession : IExecSession
    {
        private readonly Channel<ReadOnlyMemory<byte>> output = Channel.CreateUnbounded<ReadOnlyMemory<byte>>();
        private readonly TaskCompletionSource resizeProcessed = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public IAsyncEnumerable<ReadOnlyMemory<byte>> Output => ReadOutputAsync();
        public string? LastInput { get; private set; }
        public (int Cols, int Rows)? LastResize { get; private set; }
        public bool Disposed { get; private set; }

        public Task SendAsync(ReadOnlyMemory<byte> input, CancellationToken ct)
        {
            LastInput = Encoding.UTF8.GetString(input.Span);
            return Task.CompletedTask;
        }

        public Task ResizeAsync(int cols, int rows, CancellationToken ct)
        {
            LastResize = (cols, rows);
            resizeProcessed.TrySetResult();
            return Task.CompletedTask;
        }

        public ValueTask DisposeAsync()
        {
            Disposed = true;
            return ValueTask.CompletedTask;
        }

        public Task WaitForResizeAsync(CancellationToken cancellationToken)
            => resizeProcessed.Task.WaitAsync(cancellationToken);

        public void WriteOutput(string text)
            => output.Writer.TryWrite(Encoding.UTF8.GetBytes(text));

        public void CompleteOutput()
            => output.Writer.TryComplete();

        private async IAsyncEnumerable<ReadOnlyMemory<byte>> ReadOutputAsync([EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            await foreach (var chunk in output.Reader.ReadAllAsync(cancellationToken))
            {
                yield return chunk;
            }
        }
    }
}
