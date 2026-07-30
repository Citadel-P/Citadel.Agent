using Application.Security;
using Hosting.Common;
using Microsoft.Extensions.Caching.Memory;
using System.Security.Cryptography;

namespace Tests.Unit.Security;

public sealed class NonceReplayProtectionTests
{
    [Fact]
    public void TryUseNonce_ShouldAllowOnlyOneConcurrentUse()
    {
        using var cache =
            new MemoryCache(new MemoryCacheOptions());
        var replayProtection =
            new NonceReplayProtection(cache);
        byte[] nonce =
            RandomNumberGenerator.GetBytes(
                Constants.GrpcRequestMetadata.NonceSize);
        long timestamp =
            DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        int accepted = 0;

        Parallel.For(
            0,
            100,
            _ =>
            {
                if (replayProtection.TryUseNonce(nonce, timestamp))
                    Interlocked.Increment(ref accepted);
            });

        Assert.Equal(1, accepted);
    }

    [Fact]
    public void TryUseNonce_ShouldRejectARepeatedNonce()
    {
        using var cache =
            new MemoryCache(new MemoryCacheOptions());
        var replayProtection =
            new NonceReplayProtection(cache);
        byte[] nonce =
            RandomNumberGenerator.GetBytes(
                Constants.GrpcRequestMetadata.NonceSize);
        long timestamp =
            DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        Assert.True(
            replayProtection.TryUseNonce(nonce, timestamp));
        Assert.False(
            replayProtection.TryUseNonce(nonce, timestamp));
    }
}
