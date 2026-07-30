using Google.Protobuf;
using Grpc.Core;
using Grpc.Core.Interceptors;
using Hosting.Common;
using NSec.Cryptography;
using System.Buffers;
using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;

namespace Application.Security;

/// <summary>
/// - Verifies the Ed25519 signature of incoming requests.
/// - Checks the nonce for replay protection.
/// - Supports unary and server-streaming RPCs
/// <remarks>
/// - Signature verification requires exact client serialization: minor protobuf changes between client and server can break verification
/// - Does not encrypt the request body: signature only ensures authenticity, not confidentiality
/// - No protection for responses: streaming or unary responses are not signed
/// </remarks>
/// </summary>
internal sealed class AgentVerificationInterceptor(INonceReplayProtection replayProtection) : Interceptor
{
    private const int Ed25519SignatureSize = 64;

    private readonly SignatureAlgorithm algorithm = SignatureAlgorithm.Ed25519;
    private readonly PublicKey publicKey = Helpers.LoadHubPublicKeyFromEnv();

    public override async Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
        TRequest request,
        ServerCallContext context,
        UnaryServerMethod<TRequest, TResponse> continuation)
    {
        Verify(request, context);

        return await continuation(request, context);
    }

    public override async Task ServerStreamingServerHandler<TRequest, TResponse>(
        TRequest request,
        IServerStreamWriter<TResponse> responseStream,
        ServerCallContext context,
        ServerStreamingServerMethod<TRequest, TResponse> continuation)
    {
        Verify(request, context);

        await continuation(request, responseStream, context);
    }

    private void Verify<TRequest>(
        TRequest request,
        ServerCallContext context)
        where TRequest : class
    {
        if (request is not IMessage proto)
            throw new InvalidOperationException(
                "TRequest must implement IMessage");

        byte[]? timestampBytes =
            context.RequestHeaders.GetValueBytes(
                Constants.GrpcRequestMetadata.TimestampHeaderKey);

        byte[]? nonce =
            context.RequestHeaders.GetValueBytes(
                Constants.GrpcRequestMetadata.NonceHeaderKey);

        byte[]? bodyHash =
            context.RequestHeaders.GetValueBytes(
                Constants.GrpcRequestMetadata.ContentHashHeaderKey);

        byte[]? signature =
            context.RequestHeaders.GetValueBytes(
                Constants.GrpcRequestMetadata.SignatureHeaderKey);

        if (timestampBytes == null ||
            nonce == null ||
            bodyHash == null ||
            signature == null)
        {
            throw new RpcException(
                new Status(StatusCode.Unauthenticated,
                    "Missing security headers"));
        }

        if (!HasExpectedMetadataLengths(
                timestampBytes,
                nonce,
                bodyHash,
                signature))
        {
            throw new RpcException(
                new Status(StatusCode.Unauthenticated,
                    "Invalid security headers"));
        }

        long timestamp =
            BinaryPrimitives.ReadInt64LittleEndian(timestampBytes);

        long now =
            DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        if (!IsTimestampAllowed(timestamp, now))
        {
            throw new RpcException(
                new Status(StatusCode.Unauthenticated,
                    "Request expired"));
        }

        byte[] computedHash =
            RequestSigning.ComputeSha256(proto);

        if (!CryptographicOperations.FixedTimeEquals(
                computedHash,
                bodyHash))
        {
            throw new RpcException(
                new Status(StatusCode.Unauthenticated,
                    "Payload hash mismatch"));
        }
       

        byte[] signedPayload =
            RequestSigning.BuildSignedPayload(
                timestamp,
                nonce,
                context.Method,
                bodyHash);

        bool valid;
        try
        {
            valid =
                algorithm.Verify(
                    publicKey,
                    signedPayload,
                    signature);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(signedPayload);
        }

        if (!valid)
        {
            throw new RpcException(
                new Status(StatusCode.Unauthenticated,
                    "Invalid signature"));
        }

        if (!replayProtection.TryUseNonce(nonce, timestamp))
        {
            throw new RpcException(
                new Status(StatusCode.Unauthenticated,
                    "Replay attack detected"));
        }
    }

    internal static bool HasExpectedMetadataLengths(
        ReadOnlySpan<byte> timestamp,
        ReadOnlySpan<byte> nonce,
        ReadOnlySpan<byte> bodyHash,
        ReadOnlySpan<byte> signature)
    {
        return timestamp.Length == Constants.GrpcRequestMetadata.TimestampSize &&
               nonce.Length == Constants.GrpcRequestMetadata.NonceSize &&
               bodyHash.Length == Constants.GrpcRequestMetadata.Sha256Size &&
               signature.Length == Ed25519SignatureSize;
    }

    internal static bool IsTimestampAllowed(long timestamp, long now)
    {
        const long skew =
            Constants.GrpcRequestMetadata.AllowedClockSkewSeconds;

        return timestamp >= now - skew &&
               timestamp <= now + skew;
    }
}

public static class RequestSigning
{
    private const int FixedSize = Constants.GrpcRequestMetadata.TimestampSize +
                                  Constants.GrpcRequestMetadata.NonceSize +
                                  Constants.GrpcRequestMetadata.Sha256Size;

    private static readonly ConcurrentDictionary<string, byte[]> MethodCache = new();

    public static byte[] BuildSignedPayload(
    long timestamp,
    ReadOnlySpan<byte> nonce,
    string method,
    ReadOnlySpan<byte> bodyHash)
    {
        byte[] methodBytes =
            MethodCache.GetOrAdd(
                method,
                static m => Encoding.UTF8.GetBytes(m));

        byte[] payload =
            GC.AllocateUninitializedArray<byte>(
                FixedSize + methodBytes.Length);

        Span<byte> span = payload;

        BinaryPrimitives.WriteInt64LittleEndian(
            span[..8],
            timestamp);

        nonce.CopyTo(span.Slice(8, Constants.GrpcRequestMetadata.NonceSize));

        methodBytes.CopyTo(span.Slice(24, methodBytes.Length));

        bodyHash.CopyTo(span[(24 + methodBytes.Length)..]);

        return payload;
    }

    public static byte[] ComputeSha256(IMessage message)
    {
        using var sha = SHA256.Create();

        using var cryptoStream =
            new CryptoStream(Stream.Null, sha, CryptoStreamMode.Write);

        message.WriteTo(cryptoStream);

        cryptoStream.FlushFinalBlock();

        return sha.Hash!;
    }
}
