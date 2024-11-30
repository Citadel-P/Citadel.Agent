using System.Text.Json.Serialization;

namespace WebApi.Controllers.V1.Resources.System;

public sealed record SwarmPeerView
{
    [JsonPropertyName("nodeID")]
    public string NodeID { get; set; }

    [JsonPropertyName("addr")]
    public string Addr { get; set; }
}