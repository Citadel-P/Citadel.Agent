using Citadel.Agent.Volumes.V1;
using LightResults;
using Mediator;
using Refit;
using SDK.Helpers;

namespace SDK.Features.Volumes.Commands;

public sealed record class DeleteVolume (string[] Names, bool Force) : ICommand<Result<RemoveVolumeReply>>;

internal class DeleteVolumeHandler(IDockerClient dockerClient) : ICommandHandler<DeleteVolume, Result<RemoveVolumeReply>>
{
    public async ValueTask<Result<RemoveVolumeReply>> Handle(DeleteVolume command, CancellationToken cancellationToken)
    {
        try
        {
            if (command.Names.Length == 1)
            {
                await dockerClient.VolumeDelete(command.Names[0], command.Force, cancellationToken);
            }
            else
            {
                await Parallel.ForEachAsync(command.Names, new ParallelOptions() { CancellationToken = cancellationToken, MaxDegreeOfParallelism = 4 }, async (id, ct) =>
                {
                    await dockerClient.VolumeDelete(id, command.Force, cancellationToken: ct);
                });
            }

            return new RemoveVolumeReply();
        }
        catch (ApiException ex)
        {
            return ex.ToError<RemoveVolumeReply>();
        }
        catch (Exception ex)
        {
            return Result.Failure<RemoveVolumeReply>(ex.Message);
        }
    }
}
