using Agent.Server.GPlatform;
using LightResults;
using Mediator;

namespace SDK.Features.System.Queries;

public sealed record HealthCheck:  IQuery<Result<HealthCheckReply>>;

internal sealed class HealthCheckHandler(IDockerClient client) : IQueryHandler<HealthCheck, Result<HealthCheckReply>>
{
    public async ValueTask<Result<HealthCheckReply>> Handle(HealthCheck query, CancellationToken cancellationToken)
    {
        try
        {

            await client.SystemPing(cancellationToken);
            return new HealthCheckReply() { Healthy = true };
        }
        catch
        {
            return new HealthCheckReply() { Healthy = false };
        }
    }
}
