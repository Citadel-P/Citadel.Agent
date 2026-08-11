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
            try
            {
                var privateBytes = File.ReadAllBytes(options.KeyPath);
                try
                {
                    return Key.Import(algorithm, privateBytes, KeyBlobFormat.RawPrivateKey);
                }
                finally
                {
                    CryptographicOperations.ZeroMemory(privateBytes);
                }
            }
            catch (Exception ex) when (ex is CryptographicException or FormatException or IOException or UnauthorizedAccessException)
            {
                var quarantinePath = Quarantine(options.KeyPath);
                throw new InvalidDataException($"The persisted Edge Agent key is corrupt and was quarantined at '{quarantinePath}'.", ex);
            }
        }

        using var generated = new Key(algorithm, new KeyCreationParameters
        {
            ExportPolicy = KeyExportPolicies.AllowPlaintextExport
        });
        var bytes = generated.Export(KeyBlobFormat.RawPrivateKey);
        var temporaryPath = options.KeyPath + ".tmp-" + Guid.NewGuid().ToString("N");
        try
        {
            File.WriteAllBytes(temporaryPath, bytes);
            if (!OperatingSystem.IsWindows())
            {
                File.SetUnixFileMode(temporaryPath, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            }
            File.Move(temporaryPath, options.KeyPath, overwrite: false);
            return Key.Import(algorithm, bytes, KeyBlobFormat.RawPrivateKey);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(bytes);
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
    }

    private static string Quarantine(string path)
    {
        var quarantinePath = path + ".corrupt-" + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff");
        File.Move(path, quarantinePath, overwrite: false);
        return quarantinePath;
    }
}
