using Quartz;
using Microsoft.Extensions.Logging;
using SDK.Services;
using Citadel.Server.GPlatform;

namespace SDK.JobTasks;

/// <summary>
///Fetches the system info and publish the result to the Citadel server.
/// </summary>
internal sealed class SystemInfoJob(ISystemInfoService systemInfoService, gPlatform.gPlatformClient client, ILogger<SystemInfoJob> logger) : IJob
{
    public static readonly JobKey JobKey = new(nameof(SystemInfoJob), "SystemInfo");
    
    /// <inheritdoc/>
    public async ValueTask Execute(IJobExecutionContext context)
    {
        try
        {
            var systemInfo = await systemInfoService.GetSystemInfo(context.CancellationToken);
            await client.SystemInfoAsync(new Google.Protobuf.WellKnownTypes.Empty(), cancellationToken: context.CancellationToken);
        }
        catch (OperationCanceledException ex)
        {
            logger.LogInformation(ex, "Operation was canceled");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Message}", ex.Message);
        }
    }
}