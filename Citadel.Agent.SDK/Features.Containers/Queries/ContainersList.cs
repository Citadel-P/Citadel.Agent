using System.Net;
using System.Text.Json;
using Agent.Server.Containers;
using Citadel.Common;
using Hosting.Common.ErrorTypes;
using LightResults;
using Mediator;
using Refit;
using SDK.Mappers;
using SDK.Services;

namespace SDK.Features.Containers.Queries;

public sealed record ContainersList(
    bool? All,
    int? Limit,
    bool? Size,
    Dictionary<string, Dictionary<string, bool>> Filters) : IQuery<Result<ContainersListReply>>;

internal sealed class ListContainersHandler(
    IDockerClient dockerClient,
    IContainerService containerService) : IQueryHandler<ContainersList, Result<ContainersListReply>>
{
    private static readonly ParallelOptions _parallelOptions = new()
    {
        MaxDegreeOfParallelism = Environment.ProcessorCount
    };

    public async ValueTask<Result<ContainersListReply>> Handle(ContainersList query, CancellationToken cancellationToken)
    {
        string filters = null;
        if (query.Filters.Count > 0)
        {
            filters = JsonSerializer.Serialize(query.Filters);
        }

        ICollection<ContainerSummary> containerList;
        try
        {
            containerList = await dockerClient.ContainerList(
                query.All,
                query.Limit,
                query.Size,
                filters,
                cancellationToken).ConfigureAwait(false);
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return Result.Failure<ContainersListReply>(new NotFoundError(ex.Message));
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.Conflict)
        {
            return Result.Failure<ContainersListReply>(new ConflictError(ex.Message));
        }

        var message = new ContainersListReply();
        message.Containers.AddRange(ContainerMapper.Map(containerList));

        List<IError> errors = null;
        _parallelOptions.CancellationToken = cancellationToken;

        // Only process running containers
        var runningContainers = message.Containers.Where(s => s.State == ContainerStateType.Running);

        await Parallel.ForEachAsync(runningContainers, _parallelOptions,
            async (container, token) =>
            {
                var statsResult = await containerService.GetStats(container.Id, token);

                if (statsResult.IsSuccess(out var stats))
                {
                    container.ContainerStatMessage = new ContainerStatMessage
                    {
                        MemoryUsage = stats.MemoryUsage,
                        MemoryLimit = stats.MemoryLimit,
                        CpuUsage = stats.CpuUsage,
                        RxBytes = stats.RxBytes,
                        TxBytes = stats.TxBytes
                    };
                }
                else
                {
                    lock (message)
                    {
                        errors ??= new List<IError>(statsResult.Errors.Count);
                        errors.AddRange(statsResult.Errors);
                    }
                }
            });

        return errors?.Count > 0
            ? Result.Failure<ContainersListReply>(errors)
            : message;
    }
}