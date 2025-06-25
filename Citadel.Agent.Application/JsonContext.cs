using System.Text.Json.Serialization;
using Hosting.DockerClient.HttpClient;

namespace Application;

[JsonSourceGenerationOptions(GenerationMode = JsonSourceGenerationMode.Default)]
[JsonSerializable(typeof(JSONMessage))]
[JsonSerializable(typeof(JSONProgress))]
[JsonSerializable(typeof(JSONError))]
internal partial class PullImageJsonContext : JsonSerializerContext
{
}
