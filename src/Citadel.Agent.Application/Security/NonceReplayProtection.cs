using Hosting.Common;
using Microsoft.Extensions.Caching.Memory;

namespace Application.Security;

internal interface INonceReplayProtection
{
    bool TryUseNonce(ReadOnlySpan<byte> nonce, long timestamp);
}

internal sealed class NonceReplayProtection(IMemoryCache cache)
    : INonceReplayProtection
{
    private readonly Lock gate = new();

    public bool TryUseNonce(ReadOnlySpan<byte> nonce, long timestamp)
    {
        object key = new Guid(nonce);
        var expiration =
            DateTimeOffset.FromUnixTimeSeconds(timestamp)
                .AddSeconds(
                    Constants.GrpcRequestMetadata.AllowedClockSkewSeconds + 1);

        using (gate.EnterScope())
        {
            if (cache.TryGetValue(key, out _))
                return false;

            cache.Set(key, true, expiration);
        }

        return true;
    }
}
