using System.Buffers;
using System.IO.Pipelines;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace SDK.Services;

public interface IStreamUtilService
{
    IAsyncEnumerable<string> MonitorStreamForMessagesAsync(Task<Stream> streamTask, CancellationToken cancellationToken = default);

    IAsyncEnumerable<T> MonitorStreamForMessagesAsync<T>(Task<Stream> streamTask, JsonTypeInfo jsonTypeInfo, CancellationToken cancellationToken = default) where T : class;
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
    public async IAsyncEnumerable<T> MonitorStreamForMessagesAsync<T>(Task<Stream> streamTask, JsonTypeInfo jsonTypeInfo, [EnumeratorCancellation] CancellationToken cancellationToken = default) where T : class
    {
        using var stream = await streamTask;
        var reader = PipeReader.Create(stream);
        
        while (true)
        {
            var result = await reader.ReadAsync(cancellationToken);
            var buffer = result.Buffer;
            SequencePosition? consumed = null;

            try
            {
                while (!buffer.IsEmpty && TryParseJson(ref buffer, out T item, jsonTypeInfo))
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

    private static bool TryParseJson<T>(ref ReadOnlySequence<byte> buffer, out T result, JsonTypeInfo jsonTypeInfo) where T : class
    {
        var reader = new Utf8JsonReader(buffer, isFinalBlock: false, default);

        try
        {
            result = JsonSerializer.Deserialize(ref reader, jsonTypeInfo) as T;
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
