using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using Hosting.Common.Converters;
using Refit;

namespace SDK.Serializer;

public sealed class STJSourceGeneratorSerializer(JsonSerializerOptions jsonSerializerOptions) : IHttpContentSerializer
{
    public static readonly JsonSerializerOptions DefaultOptions = GetDefaultJsonSerializerOptions();

    public STJSourceGeneratorSerializer() : this(DefaultOptions)
    {
    }

    public Task<T> FromHttpContentAsync<T>(HttpContent content, CancellationToken cancellationToken = default)
        => content.ReadFromJsonAsync<T>(jsonSerializerOptions, cancellationToken);

    public HttpContent ToHttpContent<T>(T item)
        => JsonContent.Create(item, options: jsonSerializerOptions);

    public string GetFieldNameForProperty(PropertyInfo propertyInfo)
    {
        _ = propertyInfo ?? throw new ArgumentNullException(nameof(propertyInfo));

        return propertyInfo.GetCustomAttributes<JsonPropertyNameAttribute>(true)
                   .Select(a => a.Name)
                   .FirstOrDefault();
    }

    /// <summary>
    /// Creates new <see cref="JsonSerializerOptions"/> and fills it with custom parameters
    /// </summary>
    private static JsonSerializerOptions GetDefaultJsonSerializerOptions()
    {
        var serializerOptions = new JsonSerializerOptions()
        {
            PropertyNameCaseInsensitive = false,
            PropertyNamingPolicy = null,
        };

        SDKContext.RegisterContexts(serializerOptions.TypeInfoResolverChain);

        serializerOptions.Converters.Add(new ObjectToInferredTypesConverter());
        serializerOptions.Converters.Add(new JsonStringEnumConverter());

        serializerOptions.Converters.Add(new NullableEnumConverter<ContainerSummaryState>());
        serializerOptions.Converters.Add(new NullableEnumConverter<HostConfigCgroupnsMode>());
        serializerOptions.Converters.Add(new NullableEnumConverter<HostConfigIsolation>());
        serializerOptions.Converters.Add(new NullableEnumConverter<SystemInfoIsolation>());
        serializerOptions.Converters.Add(new NullableEnumConverter<MountType>());
        serializerOptions.Converters.Add(new NullableEnumConverter<BindOptionsPropagation>());
        serializerOptions.Converters.Add(new NullableEnumConverter<LogConfigType>());
        serializerOptions.Converters.Add(new NullableEnumConverter<RestartPolicyName>());
        serializerOptions.Converters.Add(new NullableEnumConverter<MountPointType>());
        serializerOptions.Converters.Add(new NullableEnumConverter<ContainerStateStatus>());
        serializerOptions.Converters.Add(new NullableEnumConverter<ContainerStateStatus>()); 
        serializerOptions.Converters.Add(new NullableEnumConverter<EventMessageType>());
        serializerOptions.Converters.Add(new NullableEnumConverter<EventMessageScope>());
        serializerOptions.Converters.Add(new NullableEnumConverter<VolumeScope>());
        serializerOptions.Converters.Add(new NullableEnumConverter<AccessModeScope>());
        serializerOptions.Converters.Add(new NullableEnumConverter<AccessModeAvailability>());
        serializerOptions.Converters.Add(new NullableEnumConverter<AccessModeSharing>());
        serializerOptions.Converters.Add(new NullableEnumConverter<PublishStatusState>());

        serializerOptions.NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals;
        return serializerOptions;
    }
}

