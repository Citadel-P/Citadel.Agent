using Citadel.Server.Gplatform;
using LightResults;
using Mediator;
using SDK.Services;

namespace SDK.Features.System.Queries;

public sealed record GetSystemInfo : IQuery<Result<SystemInfoMessage>>;

internal sealed class GetSystemInfoHandler(ISystemInfoService systemInfoService) : IQueryHandler<GetSystemInfo, Result<SystemInfoMessage>>
{
    public async ValueTask<Result<SystemInfoMessage>> Handle(GetSystemInfo query, CancellationToken cancellationToken)
    {
        try
        {
            var response = await systemInfoService.GetSystemInfo(cancellationToken);
            return Result.Success(response);
        }
        catch (Exception ex)
        {
            return Result.Failure<SystemInfoMessage>(ex.Message);
        }
    }
}