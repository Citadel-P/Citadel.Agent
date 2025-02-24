using Citadel.Common;
using FluentValidation;
using Hosting.Common;
using LightResults;
using Mediator;
using SDK.Mappers;
using SDK.Services;

namespace SDK.Features.Containers.Queries;

public sealed record ContainerInspect(string ContainerId) : IQuery<Result<ContainerInspectReply>>
{
    internal sealed class Validator : AbstractValidator<ContainerInspect>
    {
        public Validator()
            => RuleFor(s => s.ContainerId).ValidContainerId();
    }
}

internal sealed class InspectContainerHandler(
    IDockerClient dockerClient,
    ICacheService cacheService) : IQueryHandler<ContainerInspect, Result<ContainerInspectReply>>
{
    public async ValueTask<Result<ContainerInspectReply>> Handle(ContainerInspect query, CancellationToken cancellationToken)
    {
        try
        {
            var response = await dockerClient.ContainerInspect(query.ContainerId, true, cancellationToken);
            return Result.Success(response.Map());
        }
        catch (Exception ex)
        {
            return Result.Failure<ContainerInspectReply>(ex.Message);
        }
    }
}
