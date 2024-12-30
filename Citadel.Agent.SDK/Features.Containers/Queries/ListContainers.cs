using LightResults;
using Mediator;

namespace SDK.Features.Containers.Queries;

public sealed record ListContainers(
    bool? All,
    int? Limit,
    bool? Size,
    IDictionary<string, IDictionary<string, bool>> Filters) : IQuery<Result<IEnumerable<ContainerSummary>>>;

internal sealed class ListContainersHandler(IDockerClient dockerClient) : IQueryHandler<ListContainers, Result<IEnumerable<ContainerSummary>>>
{
    public async ValueTask<Result<IEnumerable<ContainerSummary>>> Handle(ListContainers query, CancellationToken cancellationToken)
    {
        try
        {
            var response = await dockerClient.ContainerList(query.All, query.Limit, query.Size, query.Filters?.ToString(), cancellationToken);
            return Result.Success<IEnumerable<ContainerSummary>>(response);
        }
        catch (Exception ex)
        {
            return Result.Failure<IEnumerable<ContainerSummary>>(ex.Message);
        }
    }
}