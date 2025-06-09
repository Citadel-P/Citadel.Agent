using Citadel.Agent.Networks.V1;
using FluentValidation;
using Hosting.Common;
using LightResults;
using Mediator;
using Refit;
using SDK.Helpers;

namespace SDK.Features.Networks.Commands;

public sealed record DeleteNetwork(string[] Ids) : ICommand<Result<DeleteNetworkReply>>
{
    internal class Validator : AbstractValidator<DeleteNetwork>
    {
        public Validator()
        {
            RuleForEach(s => s.Ids).ValidHashId();
        }
    }
}

internal class DeleteNetworkHandler(IDockerClient dockerClient) : ICommandHandler<DeleteNetwork, Result<DeleteNetworkReply>>
{
    public async ValueTask<Result<DeleteNetworkReply>> Handle(DeleteNetwork command, CancellationToken cancellationToken)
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
                
            return new DeleteNetworkReply();
        }
        catch (ApiException ex)
        {
            return ex.ToError<DeleteNetworkReply>();
        }
        catch (Exception ex)
        {
            return Result.Failure<DeleteNetworkReply>(ex.Message);
        }
    }
}
