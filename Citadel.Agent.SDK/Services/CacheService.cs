using Microsoft.Extensions.Caching.Memory;

namespace SDK.Services;

public interface ICacheService
{
    string DaemonIdKey { get; }
    ValueTask<string> GetDaemonId(CancellationToken cancelationToken = default);
}

internal class CacheService(IMemoryCache memoryCache, IDockerClient dockerClient) : ICacheService
{
    public string DaemonIdKey => "DaemonId";

    /// <summary>
    /// Gets the Docker Daemon id from cache
    /// </summary>
    public async ValueTask<string> GetDaemonId(CancellationToken cancelationToken = default)
    {
        if (!memoryCache.TryGetValue(DaemonIdKey, out string daemonId))
        {
            var sysInfo = await dockerClient.SystemInfo(cancelationToken);
            memoryCache.Set(DaemonIdKey, sysInfo.ID);
            return sysInfo.ID;
        }
        else
        {
            return daemonId;
        }
    }
}
