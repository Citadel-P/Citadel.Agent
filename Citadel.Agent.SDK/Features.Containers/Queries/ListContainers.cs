using System.Text.Json;
using Citadel.Common;
using SDK.Helpers;
using LightResults;
using Mediator;
using SDK.Mappers;
using SDK.Services;
using Agent.Server.Containers;

namespace SDK.Features.Containers.Queries;

public sealed record ListContainers(
    bool? All,
    int? Limit,
    bool? Size,
    IDictionary<string, IDictionary<string, bool>> Filters) : IQuery<Result<ContainersListReply>>;

internal sealed class ListContainersHandler(
    IDockerClient dockerClient, 
    ICacheService cacheService, 
    IContainerService containerService) : IQueryHandler<ListContainers, Result<ContainersListReply>>
{
    public async ValueTask<Result<ContainersListReply>> Handle(ListContainers query, CancellationToken cancellationToken)
    {
        try
        {
            string? filters = null;
            if (query.Filters.Any())
            {
                filters = JsonSerializer.Serialize(query.Filters);
            }
            ContainersListReply message = new()
            {
                Created = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                Id = await cacheService.GetDaemonId(cancellationToken),
                Containers = { ContainerMapper.Map(await dockerClient.ContainerList(query.All, query.Limit, query.Size, filters, cancellationToken)) }
            };

            await Parallel.ForEachAsync(message.Containers.Where(s => s.State == Constants.ContainerStatRunning), async (container, token) =>
            {
                var stats = await containerService.GetStats(container.Id, cancellationToken);
                container.ContainerStatMessage = new ContainerStatMessage()
                {
                    MemoryUsage = stats.MemoryUsage,
                    MemoryLimit = stats.MemoryLimit,
                    CpuUsage = stats.CpuUsage,
                    RxBytes = stats.RxBytes,
                    TxBytes = stats.TxBytes
                };
            });

            return Result.Success(message);
        }
        catch (Exception ex)
        {
            return Result.Failure<ContainersListReply>(ex.Message);
        }
    }
}