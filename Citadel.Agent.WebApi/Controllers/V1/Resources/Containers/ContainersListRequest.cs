using SDK.Features.Containers.Queries;

namespace WebApi.Controllers.V1.Resources.Containers;

public sealed record ContainersListRequest(
    bool? All,
    int? Limit,
    bool? Size,
    IDictionary<string, IDictionary<string, bool>> Filters)
{
    internal ListContainers ToQuery() => new(All, Limit, Size, Filters);
}