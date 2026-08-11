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

        try
        {
            var json = File.ReadAllText(options.IdentityPath);
            return JsonSerializer.Deserialize(json, EdgeAgentJsonContext.Default.EdgeAgentIdentity)
                   ?? throw new JsonException("Edge Agent identity file was empty.");
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            var quarantinePath = Quarantine(options.IdentityPath);
            throw new InvalidDataException($"The persisted Edge Agent identity is corrupt and was quarantined at '{quarantinePath}'.", ex);
        }
    }

    public void Save(EdgeAgentIdentity identity)
    {
        var directory = Path.GetDirectoryName(options.IdentityPath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var json = JsonSerializer.Serialize(identity, EdgeAgentJsonContext.Default.EdgeAgentIdentity);
        var temporaryPath = options.IdentityPath + ".tmp-" + Guid.NewGuid().ToString("N");
        try
        {
            File.WriteAllText(temporaryPath, json);
            File.Move(temporaryPath, options.IdentityPath, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
    }

    public void Delete()
    {
        if (File.Exists(options.IdentityPath))
        {
            File.Delete(options.IdentityPath);
        }
    }

    private static string Quarantine(string path)
    {
        var quarantinePath = path + ".corrupt-" + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff");
        File.Move(path, quarantinePath, overwrite: false);
        return quarantinePath;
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
