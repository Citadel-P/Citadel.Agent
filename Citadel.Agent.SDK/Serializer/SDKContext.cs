using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Agent.Server.Images;
using SDK.Features.Images.Commands;

namespace SDK.Serializer;

[JsonSourceGenerationOptions(GenerationMode = JsonSourceGenerationMode.Default, UseStringEnumConverter = true)]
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
[JsonSerializable(typeof(ContainerPidsStats))]
[JsonSerializable(typeof(ContainerBlkioStats))]
[JsonSerializable(typeof(ContainerStorageStats))]
[JsonSerializable(typeof(ContainerCPUStats))]
[JsonSerializable(typeof(ContainerMemoryStats))]
[JsonSerializable(typeof(ContainerBlkioStatEntry))]
[JsonSerializable(typeof(ContainerCPUUsage))]
[JsonSerializable(typeof(Anonymous2))]
[JsonSerializable(typeof(NamedResourceSpec))]
[JsonSerializable(typeof(DiscreteResourceSpec))]
[JsonSerializable(typeof(ICollection<ContainerSummary>))]
[JsonSerializable(typeof(ContainerInspectResponse))]
[JsonSerializable(typeof(DriverData))]
[JsonSerializable(typeof(ContainerState))]
[JsonSerializable(typeof(HostConfig))]
[JsonSerializable(typeof(LogConfig))]
[JsonSerializable(typeof(PortMap))]
[JsonSerializable(typeof(Dictionary<string, ICollection<PortBinding>>))]
[JsonSerializable(typeof(PortBinding))]
[JsonSerializable(typeof(RestartPolicy))]
[JsonSerializable(typeof(Resources))]
[JsonSerializable(typeof(ICollection<BlkioWeightDevice>))]
[JsonSerializable(typeof(BlkioWeightDevice))]
[JsonSerializable(typeof(ThrottleDevice))]
[JsonSerializable(typeof(DeviceMapping))]
[JsonSerializable(typeof(DeviceRequest))]
[JsonSerializable(typeof(Ulimits))]
[JsonSerializable(typeof(Mount))]
[JsonSerializable(typeof(BindOptions))]
[JsonSerializable(typeof(VolumeOptions))]
[JsonSerializable(typeof(DriverConfig))]
[JsonSerializable(typeof(NetworkStats))]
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
[JsonSerializable(typeof(SystemDataUsageResponse))]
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
[JsonSerializable(typeof(VolumeCreateOptions))]
internal partial class VolumeContext : JsonSerializerContext
{
}

[JsonSourceGenerationOptions(GenerationMode = JsonSourceGenerationMode.Default)]
[JsonSerializable(typeof(ICollection<ImageSummary>))]
[JsonSerializable(typeof(ICollection<ImageDeleteResponseItem>))]
[JsonSerializable(typeof(ImageInspect))]
[JsonSerializable(typeof(OCIDescriptor))]
[JsonSerializable(typeof(ImageConfig))]
[JsonSerializable(typeof(HealthConfig))]
[JsonSerializable(typeof(ImageData))]
[JsonSerializable(typeof(OCIPlatform))]
[JsonSerializable(typeof(Size))]
[JsonSerializable(typeof(Size2))]
[JsonSerializable(typeof(AttestationData))]
[JsonSerializable(typeof(ICollection<ImageManifestSummary>))]
internal partial class ImageContext : JsonSerializerContext
{
}



[JsonSourceGenerationOptions(GenerationMode = JsonSourceGenerationMode.Default)]
[JsonSerializable(typeof(Network))]
[JsonSerializable(typeof(NetworkContainer))]
[JsonSerializable(typeof(ICollection<Network>))]
[JsonSerializable(typeof(NetworkCreateRequest))]
[JsonSerializable(typeof(NetworkCreateResponse))]
[JsonSerializable(typeof(ConfigReference))]
[JsonSerializable(typeof(IPAM))]
[JsonSerializable(typeof(IPAMConfig))]
[JsonSerializable(typeof(NetworkPruneResponse))]
[JsonSerializable(typeof(NetworkPruneResponse))]
internal partial class NetworkContext : JsonSerializerContext
{
}

[JsonSourceGenerationOptions(GenerationMode = JsonSourceGenerationMode.Default)]
[JsonSerializable(typeof(ICollection<EventMessage>))]
[JsonSerializable(typeof(EventMessage))]
[JsonSerializable(typeof(EventActor))]
[JsonSerializable(typeof(JSONMessage))]
[JsonSerializable(typeof(JSONProgress))]
[JsonSerializable(typeof(JSONError))]
internal partial class JsonStreamContext : JsonSerializerContext
{
}

[JsonSourceGenerationOptions(GenerationMode = JsonSourceGenerationMode.Default)]
[JsonSerializable(typeof(Dictionary<string, string>))]
[JsonSerializable(typeof(Dictionary<string, object>))]
[JsonSerializable(typeof(List<List<string>>))]
public partial class CustomTypesContext : JsonSerializerContext
{
}

[JsonSourceGenerationOptions(GenerationMode = JsonSourceGenerationMode.Default)]
[JsonSerializable(typeof(Dictionary<string, List<string>>))]
[JsonSerializable(typeof(Dictionary<string, bool>))]
internal partial class FilterJsonContext : JsonSerializerContext
{
}

public static class SDKContext
{
    public static void RegisterContexts(IList<IJsonTypeInfoResolver> typeInfoResolverChain)
    {
        typeInfoResolverChain.Add(ContainersContext.Default);
        typeInfoResolverChain.Add(ImageContext.Default);
        typeInfoResolverChain.Add(SystemContext.Default);
        typeInfoResolverChain.Add(VolumeContext.Default);
        typeInfoResolverChain.Add(NetworkContext.Default);
        typeInfoResolverChain.Add(JsonStreamContext.Default);
        typeInfoResolverChain.Add(CustomTypesContext.Default);
    }
}
