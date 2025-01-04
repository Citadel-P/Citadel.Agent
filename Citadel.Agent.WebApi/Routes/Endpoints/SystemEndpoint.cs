using Hosting.Extensions;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;
using SDK.Features.System.Queries;
using WebApi.Controllers.V1.Resources;
using SDK.Helpers;
using WebApi.Routes.Endpoints.Resources.System;

namespace WebApi.Routes.Endpoints;

/// <summary>
/// Manages the System (Docker host) requests
/// </summary>
public static class SystemEndpoint
{
    public static async Task<Results<Ok<SystemInfoView>, ProblemHttpResult>> GetSystemInfo(IMediator mediator, HttpRequest request, CancellationToken cancellationToken)
    {
        request.Headers.Append(Constants.HeaderVersionKey, Constants.GetAssemblyVersion);
        var result = await mediator.Send(new GetSystemInfo(), cancellationToken);
        return ControllerExtensions.HandleResult(result, Mapper.Map);
    }
}
