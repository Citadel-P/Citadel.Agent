using Citadel.Agent.Common.V1;
using LightResults;
using Mediator;
using SDK.Services;

namespace SDK.Features.System.Queries;

public sealed record GetPlatformInfo : IQuery<Result<PlatformInfoResponse>>;

internal sealed class GetPlatformInfoHandler(IPlatformService platformService) : IQueryHandler<GetPlatformInfo, Result<PlatformInfoResponse>>
{
    public async ValueTask<Result<PlatformInfoResponse>> Handle(GetPlatformInfo query, CancellationToken cancellationToken)
        => await platformService.GetPlatformInfo(cancellationToken);
}