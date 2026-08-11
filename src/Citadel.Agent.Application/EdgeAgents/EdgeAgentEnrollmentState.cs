using Microsoft.Extensions.Logging;
using System.Security.Cryptography;
using System.Text;

namespace Application.EdgeAgents;

internal sealed class EdgeAgentEnrollmentState(
    EdgeAgentOptions options,
    EdgeAgentKeyStore keyStore,
    EdgeAgentIdentityStore identityStore,
    ILogger<EdgeAgentEnrollmentState> logger)
{
    public bool HasEnrollmentToken => !string.IsNullOrWhiteSpace(options.ReadEnrollmentCredential());

    public EdgeAgentIdentity? LoadIdentity()
    {
        var identity = identityStore.Load();
        if (identity is null)
        {
            return null;
        }

        if (options.IsSwarmNodeProfile)
        {
            return identity;
        }

        var tokenFingerprint = CurrentEnrollmentTokenFingerprint();
        if (tokenFingerprint is null || string.IsNullOrWhiteSpace(identity.EnrollmentTokenFingerprint))
        {
            return identity;
        }

        if (string.Equals(identity.EnrollmentTokenFingerprint, tokenFingerprint, StringComparison.Ordinal))
        {
            return identity;
        }

        ResetPersistedState("configured enrollment token changed");
        return null;
    }

    public void SaveIdentity(Guid platformId, string resourceType, Guid resourceId, Guid agentId, string agentFingerprint)
    {
        var tokenFingerprint = CurrentEnrollmentTokenFingerprint()
            ?? identityStore.Load()?.EnrollmentTokenFingerprint;

        identityStore.Save(new EdgeAgentIdentity(
            platformId,
            resourceType,
            resourceId,
            agentId,
            agentFingerprint,
            tokenFingerprint));
    }

    public void ResetPersistedState(string reason)
    {
        logger.LogInformation("Clearing persisted Edge Agent identity and key because {Reason}.", reason);
        identityStore.Delete();
        keyStore.Delete();
    }

    private string? CurrentEnrollmentTokenFingerprint()
    {
        var credential = options.ReadEnrollmentCredential();
        return string.IsNullOrWhiteSpace(credential)
            ? null
            : FingerprintEnrollmentToken(credential);
    }

    public static string FingerprintEnrollmentToken(string token)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return $"SHA256:{Convert.ToHexString(bytes).ToLowerInvariant()}";
    }
}
