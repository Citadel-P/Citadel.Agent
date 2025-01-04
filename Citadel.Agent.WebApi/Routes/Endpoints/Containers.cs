using Hosting.Extensions;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using SDK;
using SDK.Features.Containers.Commands;
using WebApi.Routes.Endpoints.Resources.Containers;

namespace WebApi.Routes.Endpoints;

/// <summary>
///  Manages the docker containers requests
/// </summary>
public static class Containers
{
    public static async Task<Results<Ok<IEnumerable<ContainerSummary>>, ProblemHttpResult>> List(IMediator mediator, ContainersListRequest model, CancellationToken cancellationToken)
    {
        var response = await mediator.Send(model.ToQuery(), cancellationToken);
        return ControllerExtensions.HandleResult(response);
    }

    public static async Task<Results<Ok<LogView>, ProblemHttpResult>> StreamContainerLogs(IMediator mediator, StreamLogsRequest request, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(request.ToCommand(), cancellationToken);
        return ControllerExtensions.HandleResult(result, LogView.Map);
    }

    public static async Task<Results<NoContent, ProblemHttpResult>> StartContainers(IMediator mediator, [FromBody] string[] ids, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new PatchContainers(ids, ContainerAction.START), cancellationToken);
        return ControllerExtensions.HandleResultForNoContent(result);
    }

    public static async Task<Results<NoContent, ProblemHttpResult>> StopContainers(IMediator mediator, [FromBody] string[] ids, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new PatchContainers(ids, ContainerAction.STOP), cancellationToken);
        return ControllerExtensions.HandleResultForNoContent(result);
    }

    public static async Task<Results<NoContent, ProblemHttpResult>> PauseContainers(IMediator mediator, [FromBody] string[] ids, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new PatchContainers(ids, ContainerAction.PAUSE), cancellationToken);
        return ControllerExtensions.HandleResultForNoContent(result);
    }

    public static async Task<Results<NoContent, ProblemHttpResult>> UnpauseContainers(IMediator mediator, [FromBody] string[] ids, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new PatchContainers(ids, ContainerAction.UNPAUSE), cancellationToken);
        return ControllerExtensions.HandleResultForNoContent(result);
    }

    public static async Task<Results<NoContent, ProblemHttpResult>> RestartContainers(IMediator mediator, [FromBody] string[] ids, CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new PatchContainers(ids, ContainerAction.RESTART), cancellationToken);
        return ControllerExtensions.HandleResultForNoContent(response);
    }

    public static async Task<Results<NoContent, ProblemHttpResult>> DeleteContainers(IMediator mediator, [FromBody] string[] ids, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new PatchContainers(ids, ContainerAction.DELETE), cancellationToken);
        return ControllerExtensions.HandleResultForNoContent(result);
    }
}
