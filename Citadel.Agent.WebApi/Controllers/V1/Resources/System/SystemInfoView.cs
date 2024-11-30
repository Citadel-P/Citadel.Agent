using System.Text.Json.Serialization;

namespace WebApi.Controllers.V1.Resources.System;

public sealed record SystemInfoView
{
    /// <summary>
    /// The Docker daemon ID, it identifies the agent instance in Citadel Api
    /// </summary>
    [JsonPropertyName("id")]
    public string ID { get; set; }

    [JsonPropertyName("created")]
    public long Created { get; set; }

    [JsonPropertyName("memoryUsage")]
    public double MemoryUsage { get; set; }

    [JsonPropertyName("cpuUsage")]
    public double CpuUsage { get; set; }

    [JsonPropertyName("rxBytes")]
    public double? RxBytes { get; set; }

    [JsonPropertyName("txBytes")]
    public double? TxBytes { get; set; }

    [JsonPropertyName("networksCount")]
    public short NetworksCount { get; set; }

    [JsonPropertyName("volumesCount")]
    public short VolumesCount { get; set; }

    [JsonPropertyName("agentVersion")]
    public string AgentVersion { get; set; }

    [JsonPropertyName("containers")]
    public long Containers { get; set; }

    [JsonPropertyName("containersRunning")]
    public long ContainersRunning { get; set; }

    [JsonPropertyName("containersPaused")]
    public long ContainersPaused { get; set; }

    [JsonPropertyName("containersStopped")]
    public long ContainersStopped { get; set; }

    [JsonPropertyName("images")]
    public long Images { get; set; }

    [JsonPropertyName("driver")]
    public string Driver { get; set; }

    [JsonPropertyName("driverStatus")]
    public IList<string[]> DriverStatus { get; set; }

    [JsonPropertyName("operatingSystem")]
    public string OperatingSystem { get; set; }

    [JsonPropertyName("osVersion")]
    public string OSVersion { get; set; }

    [JsonPropertyName("osType")]
    public string OSType { get; set; }

    [JsonPropertyName("architecture")]
    public string Architecture { get; set; }

    [JsonPropertyName("nCPU")]
    public long NCPU { get; set; }

    [JsonPropertyName("memTotal")]
    public long MemTotal { get; set; }

    [JsonPropertyName("serverVersion")]
    public string ServerVersion { get; set; }

    [JsonPropertyName("swarm")]
    public SwarmInfoView Swarm { get; set; }
}