using Citadel.Agent.Common.V1;
using FluentValidation;
using Hosting.Common;
using Hosting.DockerClient;
using LightResults;
using Mediator;
using Refit;
using Hosting.DockerClient.Extensions;
using Application.Mappers;

namespace Application.Features.Containers.Queries;

public sealed record ContainerInspect(string ContainerId) : IQuery<Result<InspectContainerResponse>>
{
    internal sealed class Validator : AbstractValidator<ContainerInspect>
    {
        public Validator()
            => RuleFor(s => s.ContainerId).ValidContainerId();
    }
}

internal sealed class InspectContainerHandler(IDockerClient dockerClient) : IQueryHandler<ContainerInspect, Result<InspectContainerResponse>>
{
    public async ValueTask<Result<InspectContainerResponse>> Handle(ContainerInspect query, CancellationToken cancellationToken)
    {
        try
        {
            var response = await dockerClient.ContainerInspect(query.ContainerId, true, cancellationToken);
            return Result.Success(response.Map());
        }
        catch (ApiException ex)
        {
            return ex.ToError<InspectContainerResponse>();
        }
        catch (Exception ex)
        {
            return Result.Failure<InspectContainerResponse>(ex.Message);
        }
    }
}
