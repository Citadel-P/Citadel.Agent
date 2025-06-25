using Citadel.Agent.Volumes.V1;
using Hosting.DockerClient;
using LightResults;
using Mediator;
using Refit;
using Hosting.DockerClient.Extensions;

namespace Application.Features.Volumes.Commands;

public sealed record class DeleteVolume (string[] Names, bool Force) : ICommand<Result<RemoveVolumeResponse>>;

internal class DeleteVolumeHandler(IDockerClient dockerClient) : ICommandHandler<DeleteVolume, Result<RemoveVolumeResponse>>
{
    public async ValueTask<Result<RemoveVolumeResponse>> Handle(DeleteVolume command, CancellationToken cancellationToken)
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

            return new RemoveVolumeResponse();
        }
        catch (ApiException ex)
        {
            return ex.ToError<RemoveVolumeResponse>();
        }
        catch (Exception ex)
        {
            return Result.Failure<RemoveVolumeResponse>(ex.Message);
        }
    }
}
