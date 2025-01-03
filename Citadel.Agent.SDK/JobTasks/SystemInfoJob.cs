using Quartz;
using Microsoft.Extensions.Logging;
using SDK.Services;

namespace SDK.JobTasks;

/// <summary>
/// A background job that fetches the system info and publish it to the bus
/// </summary>
internal sealed class SystemInfoJob(ISystemInfoService systemInfoService, ICitadelClient citadelClient, ILogger<SystemInfoJob> logger) : IJob
{
    public static readonly JobKey JobKey = new(nameof(SystemInfoJob), "SystemInfo");
    
    /// <inheritdoc/>
    public async ValueTask Execute(IJobExecutionContext context)
    {
        try
        {
            var systemInfo = await systemInfoService.GetSystemInfo(context.CancellationToken);
            await citadelClient.SystemInfo(systemInfo, context.CancellationToken);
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