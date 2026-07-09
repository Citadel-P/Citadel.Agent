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
    public bool TryUseNonce(ReadOnlySpan<byte> nonce, long timestamp)
    {
        string key = Convert.ToHexString(nonce);

        if (cache.TryGetValue(key, out _))
            return false;

        var expiration =
            TimeSpan.FromSeconds(Constants.GrpcRequestMetadata.AllowedClockSkewSeconds);

        cache.Set(key, true, expiration);

        return true;
    }
}
