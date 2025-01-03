using LightResults;
using Mediator;
using SDK.Services;

namespace SDK.Features.System.Queries;

public sealed record GetSystemInfo : IQuery<Result<SystemInfoRequest>>;

internal sealed class GetSystemInfoHandler(ISystemInfoService systemInfoService) : IQueryHandler<GetSystemInfo, Result<SystemInfoRequest>>
{
    public async ValueTask<Result<SystemInfoRequest>> Handle(GetSystemInfo query, CancellationToken cancellationToken)
    {
        try
        {
            var response = await systemInfoService.GetSystemInfo(cancellationToken);
            return Result.Success(response);
        }
        catch (Exception ex)
        {
            return Result.Failure<SystemInfoRequest>(ex.Message);
        }
    }
}