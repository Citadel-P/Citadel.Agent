using LightResults;
using Mediator;

namespace SDK.Features.System.Queries;

public sealed record GetSystemInfo : IQuery<Result<SystemInfo>>;

internal sealed class GetSystemInfoHandler(IDockerClient dockerClient) : IQueryHandler<GetSystemInfo, Result<SystemInfo>>
{
    public async ValueTask<Result<SystemInfo>> Handle(GetSystemInfo query, CancellationToken cancellationToken)
    {
        try
        {
            var response = await dockerClient.SystemInfo(cancellationToken);
            return Result.Ok(response);
        }
        catch (Exception ex)
        {
            return Result.Fail<SystemInfo>(ex.Message);
        }
    }
}