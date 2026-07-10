using NSec.Cryptography;
using System.Security.Cryptography;

namespace Application.EdgeAgents;

internal sealed class EdgeAgentKeyStore(EdgeAgentOptions options) : IDisposable
{
    private readonly SignatureAlgorithm algorithm = SignatureAlgorithm.Ed25519;
    private Key? key;
    private byte[]? publicKey;

    public Key PrivateKey => key ??= LoadOrCreateKey();

    public byte[] PublicKey
        => publicKey ??= PrivateKey.PublicKey.Export(KeyBlobFormat.RawPublicKey);

    public string Fingerprint
    {
        get
        {
            var hash = SHA256.HashData(PublicKey);
            return $"SHA256:{Convert.ToHexString(hash).ToLowerInvariant()}";
        }
    }

    public void Dispose()
        => key?.Dispose();

    public void Delete()
    {
        key?.Dispose();
        key = null;
        publicKey = null;

        if (File.Exists(options.KeyPath))
        {
            File.Delete(options.KeyPath);
        }
    }

    private Key LoadOrCreateKey()
    {
        var directory = Path.GetDirectoryName(options.KeyPath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        if (File.Exists(options.KeyPath))
        {
            var privateBytes = File.ReadAllBytes(options.KeyPath);
            return Key.Import(algorithm, privateBytes, KeyBlobFormat.RawPrivateKey);
        }

        using var generated = new Key(algorithm, new KeyCreationParameters
        {
            ExportPolicy = KeyExportPolicies.AllowPlaintextExport
        });
        var bytes = generated.Export(KeyBlobFormat.RawPrivateKey);
        File.WriteAllBytes(options.KeyPath, bytes);
        return Key.Import(algorithm, bytes, KeyBlobFormat.RawPrivateKey);
    }
}
