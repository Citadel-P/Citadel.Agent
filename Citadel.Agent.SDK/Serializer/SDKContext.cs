using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Microsoft.AspNetCore.Http.Json;

namespace SDK.Serializer;

[JsonSourceGenerationOptions(GenerationMode = JsonSourceGenerationMode.Default)]
[JsonSerializable(typeof(string[]))]
[JsonSerializable(typeof(ContainerSummary))]
[JsonSerializable(typeof(Port))]
[JsonSerializable(typeof(HostConfig2))]
[JsonSerializable(typeof(NetworkSettings2))]
[JsonSerializable(typeof(MountPoint))]
[JsonSerializable(typeof(ICollection<MountPoint>))]
[JsonSerializable(typeof(EndpointSettings))]
[JsonSerializable(typeof(EndpointIPAMConfig))]
[JsonSerializable(typeof(EndpointSettings))]
[JsonSerializable(typeof(ContainerStatsResponse))]
[JsonSerializable(typeof(PidsStats))]
[JsonSerializable(typeof(BlkioStats))]
[JsonSerializable(typeof(StorageStats))]
[JsonSerializable(typeof(CPUStats))]
[JsonSerializable(typeof(MemoryStats))]
[JsonSerializable(typeof(BlkioStatEntry))]
[JsonSerializable(typeof(CPUUsage))]
[JsonSerializable(typeof(Anonymous2))]
[JsonSerializable(typeof(NamedResourceSpec))]
[JsonSerializable(typeof(DiscreteResourceSpec))]
[JsonSerializable(typeof(ICollection<ContainerSummary>))]
internal partial class ContainersContext : JsonSerializerContext
{
}

[JsonSourceGenerationOptions(GenerationMode = JsonSourceGenerationMode.Default)]
[JsonSerializable(typeof(SystemInfo))]
[JsonSerializable(typeof(PluginsInfo))]
[JsonSerializable(typeof(RegistryServiceConfig))]
[JsonSerializable(typeof(GenericResources))]
[JsonSerializable(typeof(Runtime))]
[JsonSerializable(typeof(DefaultAddressPools))]
[JsonSerializable(typeof(IndexInfo))]
[JsonSerializable(typeof(SwarmInfo))]
[JsonSerializable(typeof(PeerNode))]
[JsonSerializable(typeof(ClusterInfo))]
[JsonSerializable(typeof(ObjectVersion))]
internal partial class SystemContext : JsonSerializerContext
{
}


[JsonSourceGenerationOptions(GenerationMode = JsonSourceGenerationMode.Default)]
[JsonSerializable(typeof(VolumeListResponse))]
[JsonSerializable(typeof(ICollection<VolumeListResponse>))]
[JsonSerializable(typeof(Volume))]
[JsonSerializable(typeof(ClusterVolume))]
[JsonSerializable(typeof(UsageData))]
[JsonSerializable(typeof(ClusterVolumeSpec))]
[JsonSerializable(typeof(PublishStatus))]
internal partial class VolumeContext : JsonSerializerContext
{
}


[JsonSourceGenerationOptions(GenerationMode = JsonSourceGenerationMode.Default)]
[JsonSerializable(typeof(Network))]
[JsonSerializable(typeof(NetworkContainer))]
[JsonSerializable(typeof(ICollection<Network>))]
internal partial class NetworkContext : JsonSerializerContext
{
}

[JsonSourceGenerationOptions(GenerationMode = JsonSourceGenerationMode.Default)]
[JsonSerializable(typeof(ICollection<EventMessage>))]
[JsonSerializable(typeof(EventMessage))]
[JsonSerializable(typeof(EventActor))]
internal partial class JsonStreamContext : JsonSerializerContext
{
}

[JsonSourceGenerationOptions(GenerationMode = JsonSourceGenerationMode.Default)]
[JsonSerializable(typeof(ContainersInfoRequest))]
[JsonSerializable(typeof(ContainerInfoRequest))]
[JsonSerializable(typeof(PortRequest))]
[JsonSerializable(typeof(ContainerStatRequest))]
[JsonSerializable(typeof(SystemInfoRequest))]
[JsonSerializable(typeof(SwarmInfoRequest))]
[JsonSerializable(typeof(SwarmPeerRequest))]
[JsonSerializable(typeof(Dictionary<string, string>))]
[JsonSerializable(typeof(Dictionary<string, object>))]
[JsonSerializable(typeof(List<List<string>>))]
[JsonSerializable(typeof(ContainerLogRequest))]
[JsonSerializable(typeof(ContainerEventRequest))]
public partial class CustomTypesContext : JsonSerializerContext
{
}

public static class SDKContext
{
    public static void RegisterContexts(IList<IJsonTypeInfoResolver> typeInfoResolverChain)
    {
        typeInfoResolverChain.Add(ContainersContext.Default);
        typeInfoResolverChain.Add(SystemContext.Default);
        typeInfoResolverChain.Add(VolumeContext.Default);
        typeInfoResolverChain.Add(NetworkContext.Default);
        typeInfoResolverChain.Add(JsonStreamContext.Default);
        typeInfoResolverChain.Add(CustomTypesContext.Default);
    }
}
