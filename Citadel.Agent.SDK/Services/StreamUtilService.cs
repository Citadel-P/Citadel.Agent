using System.Buffers;
using System.IO.Pipelines;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json.Serialization;
using System.Text.Json;
using SDK.Serializer;

namespace SDK.Services;

public interface IStreamUtilService
{
    IAsyncEnumerable<string> MonitorStreamForMessagesAsync(Task<Stream> streamTask, CancellationToken cancellationToken = default);

    IAsyncEnumerable<T> MonitorStreamForMessagesAsync<T>(Task<Stream> streamTask, CancellationToken cancellationToken = default);
}

internal class StreamUtilService : IStreamUtilService
{
    private readonly JsonSerializer serializer = new();

    public async IAsyncEnumerable<string> MonitorStreamForMessagesAsync(Task<Stream> streamTask, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        using var stream = await streamTask;
        using var reader = new StreamReader(stream, new UTF8Encoding(false));

        char[] buffer = new char[1024];
        while (!cancellationToken.IsCancellationRequested)
        {
            int read = await reader.ReadAsync(buffer, 0, buffer.Length);
            if (read == 0) break;

            var span = buffer.AsSpan(0, read);
            foreach (var line in span.ToString().Split(Environment.NewLine))
            {
                if (!string.IsNullOrWhiteSpace(line))
                {
                    yield return line;
                }
            }
        }
    }

    public async IAsyncEnumerable<T> MonitorStreamForMessagesAsync<T>(Task<Stream> streamTask, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        using var stream = await streamTask;
        await foreach (var item in serializer.Deserialize<T>(stream, cancellationToken: cancellationToken))
        {
            yield return item;
        }
    }

    internal class JsonSerializer
    {
        private readonly JsonSerializerOptions _options = new()
        {
            TypeInfoResolver = JsonStreamContext.Default,
            Converters =
            {
                new JsonDateTimeConverter(),
                new JsonNullableDateTimeConverter()
            },
        };

        // Adapted from https://github.com/dotnet/runtime/issues/33030#issuecomment-1524227075
        public async IAsyncEnumerable<T> Deserialize<T>(Stream stream, [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            var reader = PipeReader.Create(stream);
            while (true)
            {
                var result = await reader.ReadAsync(cancellationToken);
                var buffer = result.Buffer;
                while (!buffer.IsEmpty && TryParseJson(ref buffer, out var jsonDocument))
                {
                    yield return jsonDocument.Deserialize<T>(_options);
                }

                if (result.IsCompleted)
                {
                    break;
                }

                reader.AdvanceTo(buffer.Start, buffer.End);
            }

            await reader.CompleteAsync();
        }

        private static bool TryParseJson(ref ReadOnlySequence<byte> buffer, out JsonDocument jsonDocument)
        {
            var reader = new Utf8JsonReader(buffer, isFinalBlock: false, default);

            if (JsonDocument.TryParseValue(ref reader, out jsonDocument))
            {
                buffer = buffer.Slice(reader.BytesConsumed);
                return true;
            }

            return false;
        }
    }

    internal class JsonDateTimeConverter : JsonConverter<DateTime>
    {
        private static readonly DateTime UnixEpochBase = new(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            return reader.TokenType switch
            {
                JsonTokenType.Number => UnixEpochBase.AddSeconds(reader.GetInt64()),
                JsonTokenType.String => reader.GetDateTime(),
                _ => throw new NotImplementedException($"Deserializing a JSON {reader.TokenType} to DateTime is not handled.")
            };
        }

        public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
        {
            throw new NotImplementedException();
        }
    }

    internal class JsonNullableDateTimeConverter : JsonConverter<DateTime?>
    {
        private static readonly DateTime UnixEpochBase = new(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        public override DateTime? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            return reader.TokenType switch
            {
                JsonTokenType.Null => null,
                JsonTokenType.Number => UnixEpochBase.AddSeconds(reader.GetInt64()),
                JsonTokenType.String => reader.GetDateTime(),
                _ => throw new NotImplementedException($"Deserializing a JSON {reader.TokenType} to DateTime? is not handled.")
            };
        }

        public override void Write(Utf8JsonWriter writer, DateTime? value, JsonSerializerOptions options)
        {
            throw new NotImplementedException();
        }
    }
}
