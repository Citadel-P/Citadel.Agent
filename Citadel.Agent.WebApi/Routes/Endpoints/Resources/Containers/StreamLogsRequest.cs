using SDK.Features.Containers.Queries;
using System.ComponentModel.DataAnnotations;
using Agent.Server.Containers;

namespace WebApi.Routes.Endpoints.Resources.Containers;

/// <summary>
/// 
/// </summary>
/// <param name="ContainerId">Container id</param>
/// <param name="RequestId">Unique id of the request</param>
/// <param name="RequestedLogAction">Action to execute</param>
public sealed record StreamLogsRequest([Required] string ContainerId, [Required] Guid RequestId, RequestedLogAction RequestedLogAction)
{
    internal StreamContainerLogs ToCommand()
        => new(ContainerId, RequestId, RequestedLogAction);
}
