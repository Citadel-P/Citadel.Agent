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
    public async IAsyncEnumerable<string> MonitorStreamForMessagesAsync(Task<Stream> streamTask, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        using var stream = await streamTask;
        using var reader = new StreamReader(stream, new UTF8Encoding(false), bufferSize: 4096);

        var buffer = ArrayPool<char>.Shared.Rent(1024);
        var sb = new StringBuilder();

        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                int read = await reader.ReadAsync(buffer, 0, buffer.Length);
                if (read == 0) break;

                // Process span inside the same scope (no await/yield in here)
                for (int i = 0; i < read; i++)
                {
                    var ch = buffer[i];
                    if (ch == '\n')
                    {
                        var line = sb.ToString().TrimEnd('\r');
                        sb.Clear();

                        if (!string.IsNullOrWhiteSpace(line))
                            yield return line;
                    }
                    else
                    {
                        sb.Append(ch);
                    }
                }
            }

            // Final line (EOF, no newline)
            if (sb.Length > 0)
            {
                var line = sb.ToString();
                if (!string.IsNullOrWhiteSpace(line))
                    yield return line;
            }
        }
        finally
        {
            ArrayPool<char>.Shared.Return(buffer, clearArray: true);
        }
    }

    // Adapted from https://github.com/dotnet/runtime/issues/33030#issuecomment-1524227075
    public async IAsyncEnumerable<T> MonitorStreamForMessagesAsync<T>(Task<Stream> streamTask, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        using var stream = await streamTask.ConfigureAwait(false);
        var reader = PipeReader.Create(stream);

        while (true)
        {
            var result = await reader.ReadAsync(cancellationToken).ConfigureAwait(false);
            var buffer = result.Buffer;
            SequencePosition? consumed = null;

            try
            {
                while (!buffer.IsEmpty && CustomJsonSerializer.TryParseJson(ref buffer, out T? item))
                {
                    if (item != null)
                        yield return item;

                    consumed = buffer.Start; // Mark the start of processed data
                }
            }
            finally
            {
                // Advance the reader to the last processed position
                reader.AdvanceTo(consumed ?? buffer.Start, buffer.End);
            }

            if (result.IsCompleted)
            {
                break;
            }
        }

        await reader.CompleteAsync().ConfigureAwait(false);
    }

    internal class CustomJsonSerializer
    {
        private static readonly JsonSerializerOptions _options = new()
        {
            TypeInfoResolver = JsonStreamContext.Default,
            Converters =
            {
                new JsonDateTimeConverter(),
                new JsonNullableDateTimeConverter()
            },
        };

        public static bool TryParseJson<T>(ref ReadOnlySequence<byte> buffer, out T? result, JsonSerializerOptions options = null)
        {
            var reader = new Utf8JsonReader(buffer, isFinalBlock: false, default);

            try
            {
                result = JsonSerializer.Deserialize<T>(ref reader, options ?? _options);
                buffer = buffer.Slice(reader.BytesConsumed);
                return true;
            }
            catch
            {
                result = default;
                return false;
            }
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
