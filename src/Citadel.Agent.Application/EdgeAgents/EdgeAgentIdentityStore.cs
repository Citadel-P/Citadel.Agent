using System.Text.Json;
using System.Text.Json.Serialization;

namespace Application.EdgeAgents;

internal sealed class EdgeAgentIdentityStore(EdgeAgentOptions options)
{
    public EdgeAgentIdentity? Load()
    {
        if (!File.Exists(options.IdentityPath))
        {
            return null;
        }

        var json = File.ReadAllText(options.IdentityPath);
        return JsonSerializer.Deserialize(json, EdgeAgentJsonContext.Default.EdgeAgentIdentity);
    }

    public void Save(EdgeAgentIdentity identity)
    {
        var directory = Path.GetDirectoryName(options.IdentityPath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var json = JsonSerializer.Serialize(identity, EdgeAgentJsonContext.Default.EdgeAgentIdentity);
        File.WriteAllText(options.IdentityPath, json);
    }

    public void Delete()
    {
        if (File.Exists(options.IdentityPath))
        {
            File.Delete(options.IdentityPath);
        }
    }
}

internal sealed record EdgeAgentIdentity(
    Guid PlatformId,
    string ResourceType,
    Guid ResourceId,
    Guid AgentId,
    string AgentFingerprint,
    string? EnrollmentTokenFingerprint = null);

[JsonSourceGenerationOptions(GenerationMode = JsonSourceGenerationMode.Default)]
[JsonSerializable(typeof(EdgeAgentIdentity))]
internal partial class EdgeAgentJsonContext : JsonSerializerContext
{
}
