using System.Net;
using Citadel.Common;
using FluentValidation;
using Hosting.Common;
using Hosting.Common.ErrorTypes;
using LightResults;
using Mediator;
using Refit;
using SDK.Mappers;

namespace SDK.Features.Containers.Queries;

public sealed record ContainerInspect(string ContainerId) : IQuery<Result<ContainerInspectReply>>
{
    internal sealed class Validator : AbstractValidator<ContainerInspect>
    {
        public Validator()
            => RuleFor(s => s.ContainerId).ValidContainerId();
    }
}

internal sealed class InspectContainerHandler(IDockerClient dockerClient) : IQueryHandler<ContainerInspect, Result<ContainerInspectReply>>
{
    public async ValueTask<Result<ContainerInspectReply>> Handle(ContainerInspect query, CancellationToken cancellationToken)
    {
        try
        {
            var response = await dockerClient.ContainerInspect(query.ContainerId, true, cancellationToken);
            return Result.Success(response.Map());
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return Result.Failure<ContainerInspectReply>(new NotFoundError(ex.Message));
        }
        catch (Exception ex)
        {
            return Result.Failure<ContainerInspectReply>(ex.Message);
        }
    }
}
