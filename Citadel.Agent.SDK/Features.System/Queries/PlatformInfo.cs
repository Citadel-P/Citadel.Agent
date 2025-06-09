using Citadel.Agent.Common.V1;
using LightResults;
using Mediator;
using SDK.Services;

namespace SDK.Features.System.Queries;

public sealed record GetPlatformInfo : IQuery<Result<PlatformInfoMessage>>;

internal sealed class GetPlatformInfoHandler(IPlatformService platformService) : IQueryHandler<GetPlatformInfo, Result<PlatformInfoMessage>>
{
    public async ValueTask<Result<PlatformInfoMessage>> Handle(GetPlatformInfo query, CancellationToken cancellationToken)
        => await platformService.GetPlatformInfo(cancellationToken);
}