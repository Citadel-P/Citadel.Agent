using Citadel.Agent.Platforms.V1;
using LightResults;
using Mediator;

namespace SDK.Features.System.Queries;

public sealed record HealthCheck:  IQuery<Result<CheckHealthResponse>>;

internal sealed class HealthCheckHandler(IDockerClient client) : IQueryHandler<HealthCheck, Result<CheckHealthResponse>>
{
    public async ValueTask<Result<CheckHealthResponse>> Handle(HealthCheck query, CancellationToken cancellationToken)
    {
        try
        {
            await client.SystemPing(cancellationToken);
            return new CheckHealthResponse() { Healthy = true };
        }
        catch
        {
            return new CheckHealthResponse() { Healthy = false };
        }
    }
}
