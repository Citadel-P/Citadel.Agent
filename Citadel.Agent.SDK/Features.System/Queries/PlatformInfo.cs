using Citadel.Common;
using LightResults;
using Mediator;
using SDK.Services;

namespace SDK.Features.System.Queries;

public sealed record GetPlatformInfo : IQuery<Result<PlatformInfoMessage>>;

internal sealed class GetPlatformInfoHandler(IPlatformService platformService) : IQueryHandler<GetPlatformInfo, Result<PlatformInfoMessage>>
{
    public async ValueTask<Result<PlatformInfoMessage>> Handle(GetPlatformInfo query, CancellationToken cancellationToken)
    {
        try
        {
            var response = await platformService.GetPlatformInfo(cancellationToken);
            return Result.Success(response);
        }
        catch (Exception ex)
        {
            return Result.Failure<PlatformInfoMessage>(ex.Message);
        }
    }
}