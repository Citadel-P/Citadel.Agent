using FluentValidation;
using Hosting.Common;
using LightResults;
using Mediator;
using Microsoft.Extensions.Logging;
using Quartz;
using SDK.JobTasks;

namespace SDK.Features.Containers.Queries;

public sealed record StreamContainerLogs(string ContainerId, Guid RequestId, RequestedLogAction RequestedLogAction) : IQuery<Result<string>>
{
    internal sealed class Validator : AbstractValidator<StreamContainerLogs>
    {
        public Validator()
            => RuleFor(s => s.ContainerId).ValidContainerId();
    }
}

internal sealed class StreamContainerLogsHandler(ISchedulerFactory schedulerFactory, ILogger<StreamContainerLogsHandler> logger)
    : IQueryHandler<StreamContainerLogs, Result<string>>
{
    
    public async ValueTask<Result<string>> Handle(StreamContainerLogs query, CancellationToken cancellationToken)
    {
        var scheduler = await schedulerFactory.GetScheduler(cancellationToken);
        if (query.RequestedLogAction == RequestedLogAction.START)
        {
            await scheduler.EnqueueContainerLogsJob(query.ContainerId, query.RequestId, logger, cancellationToken);
        }
        else
        {
            await scheduler.AbortContainerLogsJob(query.RequestId, logger, cancellationToken);
        }

        return Result.Success(ContainerLogsJobExtension.GetJobKey(query.RequestId).Name);
    }
}

public enum RequestedLogAction
{
    START,
    STOP
}