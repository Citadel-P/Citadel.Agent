using System.Text.Json.Serialization;
using SDK;
using WebApi.Controllers.V1.Resources.Containers;

namespace WebApi.Controllers.V1.STJContext;

[JsonSourceGenerationOptions(GenerationMode = JsonSourceGenerationMode.Default)]
[JsonSerializable(typeof(string[]))]
[JsonSerializable(typeof(SystemInfo))]
[JsonSerializable(typeof(SwarmInfo))]
[JsonSerializable(typeof(PeerNode))]
[JsonSerializable(typeof(ClusterInfo))]
[JsonSerializable(typeof(SwarmSpec))]
[JsonSerializable(typeof(Orchestration))]
[JsonSerializable(typeof(Raft))]
[JsonSerializable(typeof(Dispatcher))]
[JsonSerializable(typeof(CAConfig))]
[JsonSerializable(typeof(ExternalCAs))]
[JsonSerializable(typeof(TaskDefaults))]
[JsonSerializable(typeof(LogDriver2))]
[JsonSerializable(typeof(EncryptionConfig))]
[JsonSerializable(typeof(TLSInfo))]
[JsonSerializable(typeof(IEnumerable<ContainerSummary>))]
[JsonSerializable(typeof(List<Port>))]
[JsonSerializable(typeof(HostConfig2))]
[JsonSerializable(typeof(NetworkSettings2))]
[JsonSerializable(typeof(List<MountPoint>))]
[JsonSerializable(typeof(EndpointSettings))]
[JsonSerializable(typeof(LogView))]
[JsonSerializable(typeof(StreamLogsRequest))]
[JsonSerializable(typeof(Resources.System.SystemInfoView))]
[JsonSerializable(typeof(Resources.System.SwarmPeerView))]
[JsonSerializable(typeof(Resources.System.SwarmInfoView))]
internal partial class WebApiJsonContext : JsonSerializerContext
{
}