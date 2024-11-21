namespace SDK.Factories;

using System.Net.Sockets;
using System.Runtime.InteropServices;

/// <summary>
/// Factory to generate the correct socket in order to connect to the Docker Api
/// </summary>
internal static class SocketFactory
{
    public static HttpMessageHandler CreateMessageHandler()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            return CreateSocketHandler();
        }
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            // Todo: create windows pipe
            return null;
        }

        throw new NotSupportedException("The current operating system is not supported");
    }

    private static SocketsHttpHandler CreateSocketHandler()
    {
        UnixDomainSocketEndPoint udsEndPoint = new("/var/run/docker.sock");
        UdsConnectionProvider connection = new(udsEndPoint);

        return new SocketsHttpHandler
        {
            ConnectCallback = connection.ConnectAsync
        };
    }
}