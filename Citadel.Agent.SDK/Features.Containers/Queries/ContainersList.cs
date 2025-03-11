using System.Text.Json;
using Citadel.Common;
using SDK.Helpers;
using LightResults;
using Mediator;
using SDK.Mappers;
using SDK.Services;
using Agent.Server.Containers;
using Hosting.Common.ErrorTypes;

namespace SDK.Features.Containers.Queries;

public sealed record ContainersList(
    bool? All,
    int? Limit,
    bool? Size,
    IDictionary<string, IDictionary<string, bool>> Filters) : IQuery<Result<ContainersListReply>>;

internal sealed class ListContainersHandler(
    IDockerClient dockerClient, 
    IContainerService containerService) : IQueryHandler<ContainersList, Result<ContainersListReply>>
{
    public async ValueTask<Result<ContainersListReply>> Handle(ContainersList query, CancellationToken cancellationToken)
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
                Containers = { ContainerMapper.Map(await dockerClient.ContainerList(query.All, query.Limit, query.Size, filters, cancellationToken)) }
            };

            await Parallel.ForEachAsync(message.Containers.Where(s => s.State == Constants.ContainerStatRunning), cancellationToken, async (container, token) =>
            {
                var stats = await containerService.GetStats(container.Id, token);
                container.ContainerStatMessage = new ContainerStatMessage()
                {
                    MemoryUsage = stats.MemoryUsage,
                    MemoryLimit = stats.MemoryLimit,
                    CpuUsage = stats.CpuUsage,
                    RxBytes = stats.RxBytes,
                    TxBytes = stats.TxBytes
                };
            });

            return message;
        }
        catch (Exception ex)
        {
            return Result.Failure<ContainersListReply>(new InternalServerError(ex.Message));
        }
    }
}