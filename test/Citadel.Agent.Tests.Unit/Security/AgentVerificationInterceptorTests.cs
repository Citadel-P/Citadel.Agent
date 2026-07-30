using Application.Security;
using Hosting.Common;

namespace Tests.Unit.Security;

public sealed class AgentVerificationInterceptorTests
{
    [Fact]
    public void HasExpectedMetadataLengths_ShouldAcceptValidMetadata()
    {
        var timestamp =
            new byte[Constants.GrpcRequestMetadata.TimestampSize];
        var nonce =
            new byte[Constants.GrpcRequestMetadata.NonceSize];
        var bodyHash =
            new byte[Constants.GrpcRequestMetadata.Sha256Size];
        var signature = new byte[64];

        bool valid =
            AgentVerificationInterceptor.HasExpectedMetadataLengths(
                timestamp,
                nonce,
                bodyHash,
                signature);

        Assert.True(valid);
    }

    [Theory]
    [InlineData(7, 16, 32, 64)]
    [InlineData(8, 15, 32, 64)]
    [InlineData(8, 16, 31, 64)]
    [InlineData(8, 16, 32, 63)]
    public void HasExpectedMetadataLengths_ShouldRejectMalformedMetadata(
        int timestampLength,
        int nonceLength,
        int bodyHashLength,
        int signatureLength)
    {
        bool valid =
            AgentVerificationInterceptor.HasExpectedMetadataLengths(
                new byte[timestampLength],
                new byte[nonceLength],
                new byte[bodyHashLength],
                new byte[signatureLength]);

        Assert.False(valid);
    }

    [Theory]
    [InlineData(-60, true)]
    [InlineData(60, true)]
    [InlineData(-61, false)]
    [InlineData(61, false)]
    [InlineData(long.MinValue, false)]
    [InlineData(long.MaxValue, false)]
    public void IsTimestampAllowed_ShouldApplyClockSkewWithoutOverflow(
        long offset,
        bool expected)
    {
        const long now = 1_800_000_000;
        long timestamp =
            offset is long.MinValue or long.MaxValue
                ? offset
                : now + offset;

        Assert.Equal(
            expected,
            AgentVerificationInterceptor.IsTimestampAllowed(timestamp, now));
    }
}
