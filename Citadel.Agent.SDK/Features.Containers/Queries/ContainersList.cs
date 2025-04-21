using System.ComponentModel;
using System.Net;
using System.Text.Json;
using Agent.Server.Containers;
using Citadel.Common;
using Hosting.Common.ErrorTypes;
using LightResults;
using Mediator;
using Refit;
using SDK.Helpers;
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
    public async ValueTask<Result<ContainersListReply>> Handle(ContainersList query, CancellationToken cancellationToken)
    {
        ICollection<ContainerSummary> containerList;
        string filters = query.Filters.Count > 0 ? JsonSerializer.Serialize(query.Filters) : null;
        try
        {
            containerList = await dockerClient.ContainerList(query.All, query.Limit, query.Size, filters, cancellationToken).ConfigureAwait(false);
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return Result.Failure<ContainersListReply>(new NotFoundError(ex.Message));
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.Conflict)
        {
            return Result.Failure<ContainersListReply>(new ConflictError(ex.Message));
        }

        ContainersListReply message = new()
        {
            Containers = { ContainerMapper.Map(containerList) }
        };

        var errors = new List<IError>();
        var parallelOptions = new ParallelOptions
        {
            MaxDegreeOfParallelism = Environment.ProcessorCount,
            CancellationToken = cancellationToken
        };
        await Parallel.ForEachAsync(message.Containers.Where(s => s.State == Constants.ContainerStatRunning), parallelOptions,
            async (container, token) =>
            {
                var statsResult = await containerService.GetStats(container.Id, token);
                    
                if (statsResult.IsSuccess(out var stats))
                {
                    container.ContainerStatMessage = new ContainerStatMessage()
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
                    errors.AddRange(statsResult.Errors);
                    return;
                }
                    
            });

        return errors.Count != 0
            ? Result.Failure<ContainersListReply>(errors)
            : message;
    }
}