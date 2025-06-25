using System.Text.Json;
using Citadel.Agent.Volumes.V1;
using Hosting.DockerClient;
using LightResults;
using Mediator;
using Refit;
using Hosting.DockerClient.Serializer;
using Hosting.DockerClient.Extensions;

namespace Application.Features.Volumes.Queries;

public sealed record ListVolumes(bool? Dangling = null, string? Driver = null, string? Name = null) : IQuery<Result<ListVolumesResponse>>;

internal class ListVolumesHandler(IDockerClient dockerClient) : IQueryHandler<ListVolumes, Result<ListVolumesResponse>>
{
    public async ValueTask<Result<ListVolumesResponse>> Handle(ListVolumes query, CancellationToken cancellationToken)
    {
        try
        {
            var volumes = await GetVolumes(query, cancellationToken);
            var volumeUsage = await dockerClient.SystemDataUsage([Anonymous.Volume], cancellationToken);
            var mappedVolumes = volumes.Map();
            foreach (var volume in mappedVolumes.Volumes)
            {
                var existing = volumeUsage.Volumes.FirstOrDefault(s => s.Name == volume.Name);
                if (existing != null)
                {
                    volume.InUse = existing.UsageData.RefCount > 0;
                    volume.UsageData = new UsageDataMessage() { RefCount = existing.UsageData.RefCount, Size = existing.UsageData.Size };
                }
            }

            return mappedVolumes;

        }
        catch (ApiException ex)
        {
            return ex.ToError<ListVolumesResponse>();
        }
        catch (Exception ex)
        {
            return Result.Failure<ListVolumesResponse>(ex.Message);
        }
    }

    private async Task<ICollection<Volume>> GetVolumes(ListVolumes query, CancellationToken cancellationToken)
    {
        Dictionary<string, List<string>> filters = [];
        if (query.Dangling.HasValue)
        {
            filters["dangling"] = [query.Dangling.Value.ToString().ToLower()];
        }
        if (!string.IsNullOrEmpty(query.Driver))
        {
            filters["driver"] = [query.Driver];
        }
        if (!string.IsNullOrEmpty(query.Name))
        {
            filters["name"] = [query.Name];
        }

        var searchQuery = filters.Count > 0 
            ? JsonSerializer.Serialize(filters, FilterJsonContext.Default.DictionaryStringListString) 
            : null;

        var response = await dockerClient.VolumeList(searchQuery, cancellationToken);
        return response.Volumes;
    }
}

internal static partial class MappingExtensions
{
    public static ListVolumesResponse Map(this ICollection<Volume> volumes)
    {
        return new ListVolumesResponse
        {
            Volumes = { volumes.Select(Map) }
        };    
    }

    public static VolumeResponse Map(this Volume volume)
    {
        return new VolumeResponse
        {
            Name = volume.Name,
            Driver = volume.Driver,
            Mountpoint = volume.Mountpoint,
            Scope = volume.Scope.ToString(),
            CreatedAt = volume.CreatedAt,
            InUse = false,
            Labels = { volume.Labels ?? new Dictionary<string, string>() },
            Options = { volume.Options ?? new Dictionary<string, string>() },
            Status = { volume.Status?.ToDictionary(s => s.Key, s => s.Value.ToString()) ?? [] },
        };
    }
}