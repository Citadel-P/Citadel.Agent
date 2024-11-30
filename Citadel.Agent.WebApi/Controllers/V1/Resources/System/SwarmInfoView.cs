using System.Text.Json.Serialization;

namespace WebApi.Controllers.V1.Resources.System;

public sealed record SwarmInfoView
{
    [JsonPropertyName("nodeID")]
    public string NodeID { get; set; }

    [JsonPropertyName("nodeAddr")]
    public string NodeAddr { get; set; }

    [JsonPropertyName("localNodeState")]
    public string LocalNodeState { get; set; }

    [JsonPropertyName("controlAvailable")]
    public bool ControlAvailable { get; set; }

    [JsonPropertyName("error")]
    public string Error { get; set; }

    [JsonPropertyName("remoteManagers")]
    public IList<SwarmPeerView> RemoteManagers { get; set; }

    [JsonPropertyName("nodes")]
    public long Nodes { get; set; }

    [JsonPropertyName("managers")]
    public long Managers { get; set; }
}
