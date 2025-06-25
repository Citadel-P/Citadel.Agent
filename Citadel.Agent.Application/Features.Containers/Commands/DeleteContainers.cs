using FluentValidation;
using Hosting.Common;
using Hosting.Common.ErrorTypes;
using Hosting.DockerClient;
using LightResults;
using Mediator;
using Refit;
using Hosting.DockerClient.Extensions;

namespace Application.Features.Containers.Commands;

public sealed record DeleteContainers (string[] ContainersIds, bool? V = false, bool? Force = false, bool? Link = false): ICommand<Result>
{
    internal sealed class Validator : AbstractValidator<DeleteContainers>
    {
        public Validator()
        {
            RuleForEach(s => s.ContainersIds).ValidContainerId();
        }
    }
}

internal sealed class DeleteContainersHandler(IDockerClient dockerClient) : ICommandHandler<DeleteContainers, Result>
{
    public async ValueTask<Result> Handle(DeleteContainers command, CancellationToken cancellationToken)
    {
        try
        {
            var parallelOptions = new ParallelOptions
            {
                MaxDegreeOfParallelism = Environment.ProcessorCount,
                CancellationToken = cancellationToken
            };
            await Parallel.ForEachAsync(command.ContainersIds, parallelOptions,
                async (id, cancellationToken) =>
                {
                    await dockerClient.ContainerDelete(id, command.V, command.Force, command.Link, cancellationToken);
                });
            
            return Result.Success();
        }
        catch (ApiException ex)
        {
            return ex.ToError();
        }
        catch (Exception ex)
        {
            return Result.Failure(new InternalServerError(ex.Message));
        }
    }
}
