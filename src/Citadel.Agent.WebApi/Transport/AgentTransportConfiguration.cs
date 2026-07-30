using Microsoft.AspNetCore.Server.Kestrel.Core;

namespace Agent.WebApi.Transport;

internal static class AgentTransportConfiguration
{
    public static void ConfigureTransport(
        this WebApplicationBuilder builder,
        AgentTransportSettings settings)
    {
        builder.Services.AddSingleton(_ => settings);
        builder.WebHost.ConfigureKestrel(options =>
        {
            if (settings.IsEdgeMode)
            {
                options.ListenLocalhost(
                    settings.Port,
                    listen => listen.Protocols = HttpProtocols.Http1);
                return;
            }

            options.ListenAnyIP(settings.Port, listen =>
            {
                listen.Protocols = HttpProtocols.Http2;
                if (settings.Mode != AgentTlsMode.Direct)
                {
                    return;
                }

                var certificate = settings.Certificate
                                  ?? throw new InvalidOperationException(
                                      "Direct Agent TLS has no server certificate.");
                listen.UseHttps(https =>
                {
                    https.ServerCertificate = certificate.Certificate;
                    if (certificate.Chain.Count > 0)
                    {
                        https.ServerCertificateChain = certificate.Chain;
                    }
                });
            });
        });
    }

    public static void LogTransport(
        this WebApplication app,
        AgentTransportSettings settings)
    {
        if (settings.IsEdgeMode)
        {
            app.Logger.LogInformation(
                "Edge Agent local health endpoint listening on loopback port {Port}",
                settings.Port);
            return;
        }

        if (settings.Mode == AgentTlsMode.Disabled)
        {
            app.Logger.LogWarning(
                "Citadel Agent TLS is disabled. Agent traffic on port {Port} is not encrypted.",
                settings.Port);
            return;
        }

        var certificate = settings.Certificate
                          ?? throw new InvalidOperationException(
                              "Direct Agent TLS has no server certificate.");
        app.Logger.LogInformation(
            "Citadel Agent TLS listening on port {Port}; certificate {CertificateSubject}; thumbprint {CertificateThumbprint}; expires {CertificateExpiresAt}",
            settings.Port,
            certificate.Certificate.Subject,
            certificate.Certificate.Thumbprint,
            certificate.Certificate.NotAfter.ToUniversalTime());
        if (certificate.ExpiresSoon)
        {
            app.Logger.LogWarning(
                "The Citadel Agent TLS certificate expires within 30 days at {CertificateExpiresAt}",
                certificate.Certificate.NotAfter.ToUniversalTime());
        }
    }
}
