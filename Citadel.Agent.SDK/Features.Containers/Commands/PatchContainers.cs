using System.Net;
using FluentValidation;
using Hosting.Common;
using LightResults;
using Mediator;
using Refit;

namespace SDK.Features.Containers.Commands;

public sealed record PatchContainers(string[] ContainersIds, ContainerAction Action) : ICommand<Result>
{
    internal sealed class Validator : AbstractValidator<PatchContainers>
    {
        public Validator()
            => RuleForEach(s => s.ContainersIds).ValidContainerId();
    }
}

public enum ContainerAction : uint
{
    START = 0,
    RESTART,
    STOP,
    PAUSE,
    UNPAUSE,
}

internal sealed class PatchContainersHandler(IDockerClient dockerClient) : ICommandHandler<PatchContainers, Result>
{
    public async ValueTask<Result> Handle(PatchContainers command, CancellationToken cancellationToken)
        => command.Action switch
        {
            ContainerAction.START => await Exec(Start, command.ContainersIds, cancellationToken),
            ContainerAction.STOP => await Exec(Stop, command.ContainersIds, cancellationToken),
            ContainerAction.PAUSE => await Exec(Pause, command.ContainersIds, cancellationToken),
            ContainerAction.RESTART => await Exec(Restart, command.ContainersIds, cancellationToken),
            ContainerAction.UNPAUSE => await Exec(UnPause, command.ContainersIds, cancellationToken),
            _ => throw new NotImplementedException()
        };

    private static async Task<Result> Exec(Func<string, CancellationToken, Task> action, string[] ids, CancellationToken cancellationToken)
    {
        try
        {
            await Parallel.ForEachAsync(ids, cancellationToken, async (id, cancellationToken) =>
            {
                await action(id, cancellationToken);
            });
            return Result.Success();
        }
        catch (ApiException ex)
        {
            return ex.StatusCode switch
            {
                HttpStatusCode.InternalServerError => Result.Failure(ex.Message),
                HttpStatusCode.Conflict => Result.Failure(ex.Message),
                _ => Result.Success() // for 304 and 404 errors we send a NoError response 
            };
        }
        catch (Exception ex)
        {
            return Result.Failure(ex.Message);
        }
    }

    private Task Start(string id, CancellationToken cancellationToken) =>
         dockerClient.ContainerStart(id, "_", cancellationToken);

    private Task Stop(string id, CancellationToken cancellationToken) =>
        dockerClient.ContainerStop(id, "SIGTERM", 0, cancellationToken);

    private Task Pause(string id, CancellationToken cancellationToken) =>
        dockerClient.ContainerPause(id, cancellationToken);

    private Task UnPause(string id, CancellationToken cancellationToken) =>
        dockerClient.ContainerUnpause(id, cancellationToken);

    private Task Restart(string id, CancellationToken cancellationToken) =>
        dockerClient.ContainerRestart(id, "SIGINT", 0, cancellationToken);

    private Task Delete(string id, CancellationToken cancellationToken) =>
        dockerClient.ContainerDelete(id, true, true, null, cancellationToken);
}