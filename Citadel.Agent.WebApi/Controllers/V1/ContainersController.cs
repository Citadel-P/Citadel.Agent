using Asp.Versioning;
using Mediator;
using Microsoft.AspNetCore.Mvc;
using SDK;
using SDK.Features.Containers.Commands;
using WebApi.Controllers.V1.Resources.Containers;
using Hosting.Extensions;

namespace WebApi.Controllers.V1;

/// <summary>
/// Manages the docker containers requests
/// </summary>
/// <remarks>
/// Creates a new instance of <see cref="ContainersController"/>
/// </remarks>
[ApiController]
[ApiVersion("1.0")]
[Produces("application/json")]
[Route("api/v{version:apiVersion}/[controller]")]
public sealed class ContainersController(IMediator mediator) : ControllerBase
{
    /// <summary>
    /// Returns a list of containers
    /// </summary>
    [HttpGet("list")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<ContainerSummary>>> List([FromQuery] ContainersListRequest model, CancellationToken cancellationToken)
    {
        var response = await mediator.Send(model.ToQuery(), cancellationToken);
        return this.HandleResult(response);
    }

    /// <summary>
    /// Request to (start/stop) stream container logs
    /// </summary>
    /// <param name="request">Request params</param>
    /// <param name="cancellationToken"></param>
    [HttpPost("logs/stream")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<LogView>> StreamContainerLogs(StreamLogsRequest request, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(request.ToCommand(), cancellationToken);
        return this.HandleResult(result, LogView.Map);
    }

    /// <summary>
    /// Start a container(s)
    /// </summary>
    [HttpPatch("start")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<ActionResult> StartContainers([FromBody] string[] ids, CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new PatchContainers(ids, ContainerAction.START), cancellationToken);
        return this.HandleResultForNoContent(response);
    }

    /// <summary>
    /// Stop a container(s)
    /// </summary>
    [HttpPatch("stop")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<ActionResult> StopContainers([FromBody] string[] ids, CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new PatchContainers(ids, ContainerAction.STOP), cancellationToken);
        return this.HandleResultForNoContent(response);
    }

    /// <summary>
    /// Pause a container(s)
    /// </summary>
    [HttpPatch("pause")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<ActionResult> PauseContainers([FromBody] string[] ids, CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new PatchContainers(ids, ContainerAction.PAUSE), cancellationToken);
        return this.HandleResultForNoContent(response);
    }

    /// <summary>
    /// Unpause a container(s)
    /// </summary>
    [HttpPatch("unpause")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<ActionResult> UnpauseContainers([FromBody] string[] ids, CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new PatchContainers(ids, ContainerAction.UNPAUSE), cancellationToken);
        return this.HandleResultForNoContent(response);
    }

    /// <summary>
    /// Pause a container(s)
    /// </summary>
    [HttpPatch("restart")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<ActionResult> RestartContainers([FromBody] string[] ids, CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new PatchContainers(ids, ContainerAction.RESTART), cancellationToken);
        return this.HandleResultForNoContent(response);
    }

    /// <summary>
    /// Delete a container(s)
    /// </summary>
    [HttpPatch("delete")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteContainers([FromBody] string[] ids, CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new PatchContainers(ids, ContainerAction.DELETE), cancellationToken);
        return this.HandleResultForNoContent(response);
    }
}