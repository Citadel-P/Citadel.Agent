using System.Text.Json.Serialization;

namespace SDK;

public class ContainerStatsResponse // (types.StatsJSON)
{
    [JsonPropertyName("read")]
    public DateTime Read { get; init; }

    [JsonPropertyName("preread")]
    public DateTime PreRead { get; init; }

    //[JsonPropertyName("pids_stats")]
    //public PidsStats PidsStats { get; init; }

    //[JsonPropertyName("blkio_stats")]
    //public BlkioStats BlkioStats { get; init; }

    [JsonPropertyName("num_procs")]
    public uint NumProcs { get; init; }

    //[JsonPropertyName("storage_stats")]
    //public StorageStats StorageStats { get; init; }

    [JsonPropertyName("cpu_stats")]
    public CPUStats CPUStats { get; init; }

    [JsonPropertyName("precpu_stats")]
    public CPUStats PreCPUStats { get; init; }

    [JsonPropertyName("memory_stats")]
    public MemoryStats MemoryStats { get; init; }

    [JsonPropertyName("name")]
    public string Name { get; init; }

    [JsonPropertyName("id")]
    public string ID { get; init; }

    [JsonPropertyName("networks")]
    public IDictionary<string, NetworkStats> Networks { get; init; }
}

public class NetworkStats // (types.NetworkStats)
{
    [JsonPropertyName("rx_bytes")]
    public ulong RxBytes { get; set; }

    [JsonPropertyName("rx_packets")]
    public ulong RxPackets { get; set; }

    [JsonPropertyName("rx_errors")]
    public ulong RxErrors { get; set; }

    [JsonPropertyName("rx_dropped")]
    public ulong RxDropped { get; set; }

    [JsonPropertyName("tx_bytes")]
    public ulong TxBytes { get; set; }

    [JsonPropertyName("tx_packets")]
    public ulong TxPackets { get; set; }

    [JsonPropertyName("tx_errors")]
    public ulong TxErrors { get; set; }

    [JsonPropertyName("tx_dropped")]
    public ulong TxDropped { get; set; }

    [JsonPropertyName("endpoint_id")]
    public string EndpointID { get; set; }

    [JsonPropertyName("instance_id")]
    public string InstanceID { get; set; }
}

public class BlkioStats // (types.BlkioStats)
{
    [JsonPropertyName("io_service_bytes_recursive")]
    public IList<BlkioStatEntry> IoServiceBytesRecursive { get; init; }

    [JsonPropertyName("io_serviced_recursive")]
    public IList<BlkioStatEntry> IoServicedRecursive { get; init; }

    [JsonPropertyName("io_queue_recursive")]
    public IList<BlkioStatEntry> IoQueuedRecursive { get; init; }

    [JsonPropertyName("io_service_time_recursive")]
    public IList<BlkioStatEntry> IoServiceTimeRecursive { get; init; }

    [JsonPropertyName("io_wait_time_recursive")]
    public IList<BlkioStatEntry> IoWaitTimeRecursive { get; init; }

    [JsonPropertyName("io_merged_recursive")]
    public IList<BlkioStatEntry> IoMergedRecursive { get; set; }

    [JsonPropertyName("io_time_recursive")]
    public IList<BlkioStatEntry> IoTimeRecursive { get; set; }

    [JsonPropertyName("sectors_recursive")]
    public IList<BlkioStatEntry> SectorsRecursive { get; set; }
}

public class BlkioStatEntry // (types.BlkioStatEntry)
{
    [JsonPropertyName("major")]
    public ulong Major { get; init; }

    [JsonPropertyName("minor")]
    public ulong Minor { get; init; }

    [JsonPropertyName("op")]
    public string Op { get; init; }

    [JsonPropertyName("value")]
    public ulong Value { get; init; }
}

public class PidsStats // (types.PidsStats)
{
    [JsonPropertyName("current")]
    public ulong Current { get; init; }

    [JsonPropertyName("limit")]
    public ulong Limit { get; init; }
}

public class StorageStats // (types.StorageStats)
{
    [JsonPropertyName("read_count_normalized")]
    public ulong ReadCountNormalized { get; init; }

    [JsonPropertyName("read_size_bytes")]
    public ulong ReadSizeBytes { get; init; }

    [JsonPropertyName("write_count_normalized")]
    public ulong WriteCountNormalized { get; init; }

    [JsonPropertyName("write_size_bytes")]
    public ulong WriteSizeBytes { get; init; }
}

public class CPUStats // (types.CPUStats)
{
    [JsonPropertyName("cpu_usage")]
    public CPUUsage CPUUsage { get; init; }

    [JsonPropertyName("system_cpu_usage")]
    public ulong SystemUsage { get; init; }

    [JsonPropertyName("online_cpus")]
    public uint OnlineCPUs { get; init; }

    //[JsonPropertyName("throttling_data")]
    //public ThrottlingData ThrottlingData { get; init; }
}

public class CPUUsage // (types.CPUUsage)
{
    [JsonPropertyName("total_usage")]
    public ulong TotalUsage { get; init; }

    [JsonPropertyName("percpu_usage")]
    public IList<ulong> PercpuUsage { get; init; }

    [JsonPropertyName("usage_in_kernelmode")]
    public ulong UsageInKernelmode { get; init; }

    [JsonPropertyName("usage_in_usermode")]
    public ulong UsageInUsermode { get; init; }
}

public class MemoryStats // (types.MemoryStats)
{
    [JsonPropertyName("usage")]
    public ulong Usage { get; init; }

    [JsonPropertyName("max_usage")]
    public ulong MaxUsage { get; init; }

    [JsonPropertyName("stats")]
    public IDictionary<string, ulong> Stats { get; init; }

    [JsonPropertyName("failcnt")]
    public ulong Failcnt { get; init; }

    [JsonPropertyName("limit")]
    public ulong Limit { get; init; }

    [JsonPropertyName("commitbytes")]
    public ulong Commit { get; init; }

    [JsonPropertyName("commitpeakbytes")]
    public ulong CommitPeak { get; init; }

    [JsonPropertyName("privateworkingset")]
    public ulong PrivateWorkingSet { get; init; }
}

public struct EmptyStruct
{
}

public class JSONMessage // (jsonmessage.JSONMessage)
{
    [JsonPropertyName("stream")]
    public string Stream { get; set; }

    [JsonPropertyName("status")]
    public string Status { get; set; }

    [JsonPropertyName("progressDetail")]
    public JSONProgress Progress { get; set; }

    [JsonPropertyName("progress")]
    public string ProgressMessage { get; set; }

    [JsonPropertyName("id")]
    public string ID { get; set; }

    [JsonPropertyName("from")]
    public string From { get; set; }

    [JsonPropertyName("time")]
    public DateTime Time { get; set; }

    [JsonPropertyName("timeNano")]
    public long TimeNano { get; set; }

    [JsonPropertyName("errorDetail")]
    public JSONError Error { get; set; }

    [JsonPropertyName("error")]
    public string ErrorMessage { get; set; }
}

public class JSONProgress // (jsonmessage.JSONProgress)
{
    [JsonPropertyName("current")]
    public long Current { get; set; }

    [JsonPropertyName("total")]
    public long Total { get; set; }

    [JsonPropertyName("start")]
    public long Start { get; set; }

    [JsonPropertyName("hidecounts")]
    public bool HideCounts { get; set; }

    [JsonPropertyName("units")]
    public string Units { get; set; }

    [JsonPropertyName("winSize")]
    public long winSize { get; set; }
}

public class JSONError // (jsonmessage.JSONError)
{
    [JsonPropertyName("code")]
    public long Code { get; set; }

    [JsonPropertyName("message")]
    public string Message { get; set; }
}