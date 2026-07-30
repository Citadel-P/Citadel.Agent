using Agent.WebApi.Transport;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Tests.Unit.Transport;

[Collection(EnvironmentVariableCollection.Name)]
public sealed class AgentTransportSettingsTests : IDisposable
{
    private static readonly string[] Variables =
    [
        "CITADEL_AGENT_MODE",
        "CITADEL_AGENT_PORT",
        "CITADEL_AGENT_TLS_MODE",
        "CITADEL_AGENT_TLS_CERTIFICATE_PATH",
        "CITADEL_AGENT_TLS_PRIVATE_KEY_PATH"
    ];

    private readonly Dictionary<string, string?> originalEnvironment =
        Variables.ToDictionary(
            variable => variable,
            Environment.GetEnvironmentVariable);

    public AgentTransportSettingsTests()
    {
        foreach (var variable in Variables)
        {
            Environment.SetEnvironmentVariable(variable, null);
        }
    }

    public void Dispose()
    {
        foreach (var (variable, value) in originalEnvironment)
        {
            Environment.SetEnvironmentVariable(variable, value);
        }
    }

    [Fact]
    public void Load_DefaultsToDisabledWithoutCertificateConfiguration()
    {
        using var settings = AgentTransportSettings.Load();

        Assert.False(settings.IsEdgeMode);
        Assert.Equal(AgentTlsMode.Disabled, settings.Mode);
        Assert.Equal(9000, settings.Port);
        Assert.Null(settings.Certificate);
    }

    [Fact]
    public void Load_AcceptsExplicitDisabledModeInDevelopment()
    {
        Environment.SetEnvironmentVariable(
            "CITADEL_AGENT_TLS_MODE",
            "Disabled");

        using var settings = AgentTransportSettings.Load();

        Assert.False(settings.IsEdgeMode);
        Assert.Equal(AgentTlsMode.Disabled, settings.Mode);
        Assert.Equal(9000, settings.Port);
        Assert.Null(settings.Certificate);
    }

    [Fact]
    public void Load_RejectsNumericMode()
    {
        Environment.SetEnvironmentVariable(
            "CITADEL_AGENT_TLS_MODE",
            "1");

        var exception = Assert.Throws<InvalidOperationException>(
            AgentTransportSettings.Load);

        Assert.Contains("Direct or Disabled", exception.Message);
    }

    [Fact]
    public void Load_RejectsCertificateSettingsInDisabledMode()
    {
        Environment.SetEnvironmentVariable(
            "CITADEL_AGENT_TLS_MODE",
            "Disabled");
        Environment.SetEnvironmentVariable(
            "CITADEL_AGENT_TLS_CERTIFICATE_PATH",
            "/tmp/agent.pem");

        var exception = Assert.Throws<InvalidOperationException>(
            AgentTransportSettings.Load);

        Assert.Contains("not valid", exception.Message);
    }

    [Fact]
    public void Load_ParsesModeAndPortCaseInsensitively()
    {
        Environment.SetEnvironmentVariable(
            "CITADEL_AGENT_TLS_MODE",
            "disabled");
        Environment.SetEnvironmentVariable(
            "CITADEL_AGENT_PORT",
            "9443");

        using var settings = AgentTransportSettings.Load();

        Assert.Equal(AgentTlsMode.Disabled, settings.Mode);
        Assert.Equal(9443, settings.Port);
    }

    [Fact]
    public void Load_AcceptsValidDirectPemCertificate()
    {
        var directory = Path.Combine(
            Path.GetTempPath(),
            $"citadel-agent-tls-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            var (certificatePath, keyPath) =
                WriteServerCertificate(directory);

            Environment.SetEnvironmentVariable(
                "CITADEL_AGENT_TLS_MODE",
                "Direct");
            Environment.SetEnvironmentVariable(
                "CITADEL_AGENT_TLS_CERTIFICATE_PATH",
                certificatePath);
            Environment.SetEnvironmentVariable(
                "CITADEL_AGENT_TLS_PRIVATE_KEY_PATH",
                keyPath);

            using var settings = AgentTransportSettings.Load();

            Assert.Equal(AgentTlsMode.Direct, settings.Mode);
            Assert.NotNull(settings.Certificate);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task DirectMode_ServesHttp2OverTls()
    {
        var directory = Path.Combine(
            Path.GetTempPath(),
            $"citadel-agent-tls-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            var port = GetAvailablePort();
            var (certificatePath, keyPath) =
                WriteServerCertificate(directory);
            Environment.SetEnvironmentVariable(
                "CITADEL_AGENT_TLS_MODE",
                "Direct");
            Environment.SetEnvironmentVariable(
                "CITADEL_AGENT_PORT",
                port.ToString());
            Environment.SetEnvironmentVariable(
                "CITADEL_AGENT_TLS_CERTIFICATE_PATH",
                certificatePath);
            Environment.SetEnvironmentVariable(
                "CITADEL_AGENT_TLS_PRIVATE_KEY_PATH",
                keyPath);

            using var settings = AgentTransportSettings.Load();
            var builder = WebApplication.CreateSlimBuilder();
            builder.ConfigureTransport(settings);
            await using var app = builder.Build();
            app.MapGet("/health", () => Results.Ok());
            await app.StartAsync(TestContext.Current.CancellationToken);

            using var handler = new HttpClientHandler
            {
                ServerCertificateCustomValidationCallback =
                    (_, certificate, _, _) =>
                        certificate?.GetCertHashString()
                        == settings.Certificate!.Certificate
                            .GetCertHashString()
            };
            using var client = new HttpClient(handler);
            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                $"https://localhost:{port}/health")
            {
                Version = HttpVersion.Version20,
                VersionPolicy = HttpVersionPolicy.RequestVersionExact
            };

            using var response = await client.SendAsync(
                request,
                TestContext.Current.CancellationToken);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal(HttpVersion.Version20, response.Version);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static (string CertificatePath, string KeyPath)
        WriteServerCertificate(string directory)
    {
        using var key = RSA.Create(2048);
        var request = new CertificateRequest(
            "CN=localhost",
            key,
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);
        var subjectAlternativeNames = new SubjectAlternativeNameBuilder();
        subjectAlternativeNames.AddDnsName("localhost");
        request.CertificateExtensions.Add(
            subjectAlternativeNames.Build());
        request.CertificateExtensions.Add(
            new X509EnhancedKeyUsageExtension(
                new OidCollection
                {
                    new("1.3.6.1.5.5.7.3.1")
                },
                critical: false));
        using var certificate = request.CreateSelfSigned(
            DateTimeOffset.UtcNow.AddMinutes(-1),
            DateTimeOffset.UtcNow.AddDays(7));
        var certificatePath = Path.Combine(directory, "agent.crt");
        var keyPath = Path.Combine(directory, "agent.key");
        File.WriteAllText(
            certificatePath,
            certificate.ExportCertificatePem());
        File.WriteAllText(keyPath, key.ExportPkcs8PrivateKeyPem());
        return (certificatePath, keyPath);
    }

    private static int GetAvailablePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        try
        {
            return ((IPEndPoint)listener.LocalEndpoint).Port;
        }
        finally
        {
            listener.Stop();
        }
    }

}
