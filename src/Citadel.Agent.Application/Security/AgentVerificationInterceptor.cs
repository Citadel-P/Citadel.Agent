using System.Buffers;
using System.Buffers.Binary;
using Google.Protobuf;
using Grpc.Core;
using Grpc.Core.Interceptors;
using Hosting.Common;
using NSec.Cryptography;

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
public class AgentVerificationInterceptor : Interceptor
{
    private readonly SignatureAlgorithm algo = SignatureAlgorithm.Ed25519;
    private const int NonceSize = 8;
    private const int AllowedNonceSkewSeconds = 60;
    private readonly PublicKey hubPublicKey;

    public AgentVerificationInterceptor()
    {
        hubPublicKey = Helpers.LoadHubPublicKeyFromEnv();
    }

    // Unary calls
    public override async Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
        TRequest request,
        ServerCallContext context,
        UnaryServerMethod<TRequest, TResponse> continuation)
        where TRequest : class
        where TResponse : class
    {
        await VerifySignatureAsync(request, context);
        return await continuation(request, context);
    }
    
    // Server-streaming calls
    public override async Task ServerStreamingServerHandler<TRequest, TResponse>(
        TRequest request,
        IServerStreamWriter<TResponse> responseStream,
        ServerCallContext context,
        ServerStreamingServerMethod<TRequest, TResponse> continuation)
        where TRequest : class
        where TResponse : class
    {
        await VerifySignatureAsync(request, context);
        await continuation(request, responseStream, context);
    }

    private async Task VerifySignatureAsync<TRequest>(TRequest request, ServerCallContext context)
        where TRequest : class
    {
        if (request is not IMessage protoMessage)
            throw new InvalidOperationException("TRequest must implement IMessage");

        // Read headers
        var nonceHeader = context.RequestHeaders.GetValueBytes(Constants.NonceHeaderKey);
        var signatureHeader = context.RequestHeaders.GetValueBytes(Constants.SignatureHeaderKey);

        if (nonceHeader == null || signatureHeader == null)
            throw new RpcException(new Status(StatusCode.Unauthenticated, "Missing signature headers"));

        int messageSize = protoMessage.CalculateSize();
        int totalSize = NonceSize + messageSize;
        byte[] buffer = ArrayPool<byte>.Shared.Rent(totalSize);

        try
        {
            var span = buffer.AsSpan(0, totalSize);
            var nonceSpan = span[..NonceSize];
            var messageSpan = span.Slice(NonceSize, messageSize);

            // copy nonce from header
            nonceHeader.CopyTo(nonceSpan);

            // serialize message into buffer
            protoMessage.WriteTo(messageSpan);

            // verify Ed25519 signature
            if (!algo.Verify(hubPublicKey, span, signatureHeader))
                throw new RpcException(new Status(StatusCode.Unauthenticated, "Invalid signature"));

            // replay protection
            long ts = BinaryPrimitives.ReadInt64LittleEndian(nonceSpan);
            if (Math.Abs(DateTimeOffset.UtcNow.ToUnixTimeSeconds() - ts) > AllowedNonceSkewSeconds)
                throw new RpcException(new Status(StatusCode.Unauthenticated, "Stale nonce"));
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }

        await Task.CompletedTask;
    }
}