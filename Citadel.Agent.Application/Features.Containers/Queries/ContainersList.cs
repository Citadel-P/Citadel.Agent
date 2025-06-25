using System.Text.Json;
using Citadel.Agent.Common.V1;
using Citadel.Agent.Containers.V1;
using Hosting.DockerClient;
using LightResults;
using Mediator;
using Refit;
using Application.Mappers;
using Hosting.DockerClient.Services;
using Hosting.DockerClient.Serializer;
using Hosting.DockerClient.Extensions;

namespace Application.Features.Containers.Queries;

public sealed record ContainersList(
    bool? All,
    int? Limit,
    bool? Size,
    Dictionary<string, Dictionary<string, bool>> Filters) : IQuery<Result<ListContainersResponse>>;

internal sealed class ListContainersHandler(
    IDockerClient dockerClient,
    IContainerService containerService) : IQueryHandler<ContainersList, Result<ListContainersResponse>>
{
    private static readonly ParallelOptions _parallelOptions = new()
    {
        MaxDegreeOfParallelism = 4,
    };

    public async ValueTask<Result<ListContainersResponse>> Handle(ContainersList query, CancellationToken cancellationToken)
    {
        string? filters = null;
        if (query.Filters.Count > 0)
        {
            filters = JsonSerializer.Serialize(query.Filters, FilterJsonContext.Default.DictionaryStringBoolean);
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
        catch (ApiException ex)
        {
            return ex.ToError<ListContainersResponse>();
        }

        var message = new ListContainersResponse()
        {
            Containers = { ContainerMapper.Map(containerList).ToDictionary(s => s.Id, s => s) }
        };

        // Only process running containers
        var runningContainers = message.Containers.Where(s => s.Value.State == ContainerStateType.Running).ToArray();

        // Pre-allocate array for results
        var results = new Result<ContainerStatMessage>[runningContainers.Length];
        _parallelOptions.CancellationToken = cancellationToken;

        await Parallel.ForEachAsync(runningContainers, _parallelOptions, async (container, token) =>
        {
            var index = Array.IndexOf(runningContainers, container);
            var containerStat = await containerService.GetStats(container.Key, token);
            if (containerStat != null)
            {
                results[index] = containerStat.Map();
            }
        });

        // Process results after parallel execution completes
        var errors = new List<IError>();
        for (int i = 0; i < runningContainers.Length; i++)
        {
            var container = runningContainers[i];
            var result = results[i];

            if (result.IsSuccess(out var stats))
            {
                container.Value.ContainerStatMessage = new ContainerStatMessage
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
                errors.AddRange(result.Errors);
            }
        }

        return errors.Count > 0
            ? Result.Failure<ListContainersResponse>(errors)
            : message;
    }
}