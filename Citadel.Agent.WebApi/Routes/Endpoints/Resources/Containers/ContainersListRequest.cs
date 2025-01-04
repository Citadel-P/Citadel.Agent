using System.Reflection;
using System.Text.Json;
using SDK.Features.Containers.Queries;

namespace WebApi.Routes.Endpoints.Resources.Containers;

public sealed record ContainersListRequest(
    bool? All,
    int? Limit,
    bool? Size,
    IDictionary<string, IDictionary<string, bool>> Filters)
{
    internal ListContainers ToQuery() => new(All, Limit, Size, Filters);

    public static ValueTask<ContainersListRequest> BindAsync(HttpContext context, ParameterInfo parameter)
    {
        var all = context.Request.Query.TryGetValue("all", out var allStr) ? (bool?)bool.Parse(allStr) : null;
        var limit = context.Request.Query.TryGetValue("limit", out var limitStr) ? (int?)int.Parse(limitStr) : null;
        var size = context.Request.Query.TryGetValue("size", out var sizeStr) ? (bool?)bool.Parse(sizeStr) : null;
        var filters = context.Request.Query.TryGetValue("filters", out var filtersStr) ? JsonSerializer.Deserialize<IDictionary<string, IDictionary<string, bool>>>(filtersStr) : null;
        return ValueTask.FromResult(new ContainersListRequest(all, limit, size, filters));
    }
}