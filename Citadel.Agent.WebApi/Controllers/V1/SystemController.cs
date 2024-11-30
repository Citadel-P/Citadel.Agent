using Asp.Versioning;
using Mediator;
using Microsoft.AspNetCore.Mvc;
using SDK.Features.System.Queries;
using Hosting.Extensions;
using Hosting.Extensions.OpenApi;
using SDK.Helpers;
using WebApi.Controllers.V1.Resources.System;
using WebApi.Controllers.V1.Resources;

namespace WebApi.Controllers.V1;

///// <summary>
///// Manages the System (Docker host) requests
///// </summary>
[ApiController]
[ApiVersion("1.0")]
[Produces("application/json")]
[Route("api/v{version:apiVersion}/[controller]")]
public sealed class SystemController(IMediator mediator) : ControllerBase
{
    /// <summary>
    /// Returns the system info
    /// </summary>
    [HttpGet("info")]
    [ProducesResponseHeader(Constants.HeaderVersionKey, StatusCodes.Status200OK, "The current agent version")]
    [ProducesResponseType(typeof(SystemInfoView), StatusCodes.Status200OK)]
    public async Task<ActionResult<SystemInfoView>> GetSystemInfo(CancellationToken cancellationToken)
    {
        Response.Headers.Append(Constants.HeaderVersionKey, Constants.GetAssemblyVersion);
        var response = await mediator.Send(new GetSystemInfo(), cancellationToken);
        return this.HandleResult(response, Mapper.Map);
    }
}