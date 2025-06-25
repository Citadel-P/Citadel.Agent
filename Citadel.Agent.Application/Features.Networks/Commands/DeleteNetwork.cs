using Citadel.Agent.Networks.V1;
using FluentValidation;
using Hosting.Common;
using Hosting.DockerClient;
using LightResults;
using Mediator;
using Refit;
using Hosting.DockerClient.Extensions;

namespace Application.Features.Networks.Commands;

public sealed record DeleteNetwork(string[] Ids) : ICommand<Result<DeleteNetworkResponse>>
{
    internal class Validator : AbstractValidator<DeleteNetwork>
    {
        public Validator()
        {
            RuleForEach(s => s.Ids).ValidHashId();
        }
    }
}

internal class DeleteNetworkHandler(IDockerClient dockerClient) : ICommandHandler<DeleteNetwork, Result<DeleteNetworkResponse>>
{
    public async ValueTask<Result<DeleteNetworkResponse>> Handle(DeleteNetwork command, CancellationToken cancellationToken)
    {
        try
        {
            if (command.Ids.Length == 1)
            {
                await dockerClient.NetworkDelete(command.Ids[0], cancellationToken);
            }
            else
            {
                await Parallel.ForEachAsync(command.Ids, new ParallelOptions() { CancellationToken = cancellationToken, MaxDegreeOfParallelism = 4 }, async (id, ct) =>
                {
                    await dockerClient.NetworkDelete(id, cancellationToken: ct);
                });
            }
                
            return new DeleteNetworkResponse();
        }
        catch (ApiException ex)
        {
            return ex.ToError<DeleteNetworkResponse>();
        }
        catch (Exception ex)
        {
            return Result.Failure<DeleteNetworkResponse>(ex.Message);
        }
    }
}
