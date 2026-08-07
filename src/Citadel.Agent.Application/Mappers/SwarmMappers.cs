using Citadel.Swarm.V1;
using Google.Protobuf.WellKnownTypes;
using Hosting.DockerClient.Models.Swarm;

namespace Application.Mappers;

internal static class SwarmMappers
{
    internal static ListSwarmNodesResponse Map(this IReadOnlyList<SwarmNodeResult> nodes)
    {
        var response = new ListSwarmNodesResponse();
        response.Nodes.Add(nodes.Select(Map));
        return response;
    }

    internal static SwarmNodeMessage Map(this SwarmNodeResult node)
    {
        var message = new SwarmNodeMessage
        {
            Id = node.Id,
            VersionIndex = checked((ulong)node.VersionIndex),
            Hostname = node.Hostname,
            Role = node.Role,
            IsLeader = node.IsLeader,
            Reachability = node.Reachability,
            Status = node.Status,
            StatusMessage = node.StatusMessage ?? string.Empty,
            Availability = node.Availability,
            EngineVersion = node.EngineVersion,
            OperatingSystem = node.OperatingSystem,
            Architecture = node.Architecture,
            Address = node.Address,
            RunningTaskCount = node.RunningTaskCount,
            DesiredTaskCount = node.DesiredTaskCount
        };
        foreach (var (key, value) in node.Labels)
            message.Labels.Add(key, value);
        if (node.CreatedAt is { } createdAt)
            message.CreatedAt = Timestamp.FromDateTimeOffset(createdAt);
        if (node.UpdatedAt is { } updatedAt)
            message.UpdatedAt = Timestamp.FromDateTimeOffset(updatedAt);
        return message;
    }

    internal static ListSwarmServicesResponse Map(this IReadOnlyList<SwarmServiceResult> values) =>
        Add(new ListSwarmServicesResponse(), values, static (response, value) => response.Services.Add(value.Map()));
    internal static SwarmServiceMessage Map(this SwarmServiceResult value)
    {
        var message = new SwarmServiceMessage
        {
            Id = value.Id, VersionIndex = checked((ulong)value.VersionIndex), Name = value.Name,
            Mode = value.Mode, Image = value.Image, RunningTaskCount = value.RunningTaskCount,
            DesiredTaskCount = value.DesiredTaskCount, UpdateState = value.UpdateState,
            UpdateMessage = value.UpdateMessage ?? string.Empty,
            RuntimeHash = value.RuntimeHash,
            ForceUpdate = value.ForceUpdate
        };
        message.Ports.Add(value.Ports); message.NetworkIds.Add(value.NetworkIds);
        message.SecretIds.Add(value.SecretIds); message.ConfigIds.Add(value.ConfigIds);
        AddLabels(message.Labels, value.Labels);
        SetTimestamps(value.CreatedAt, value.UpdatedAt, created => message.CreatedAt = created, updated => message.UpdatedAt = updated);
        return message;
    }

    internal static ListSwarmTasksResponse Map(this IReadOnlyList<SwarmTaskResult> values) =>
        Add(new ListSwarmTasksResponse(), values, static (response, value) => response.Tasks.Add(value.Map()));
    internal static SwarmTaskMessage Map(this SwarmTaskResult value)
    {
        var message = new SwarmTaskMessage
        {
            Id = value.Id, VersionIndex = checked((ulong)value.VersionIndex), Name = value.Name,
            ServiceId = value.ServiceId, NodeId = value.NodeId, DesiredState = value.DesiredState,
            State = value.State, StatusMessage = value.StatusMessage ?? string.Empty,
            Error = value.Error ?? string.Empty, Image = value.Image,
            ContainerId = value.ContainerId ?? string.Empty
        };
        if (value.Slot is { } slot) message.Slot = slot;
        message.Ports.Add(value.Ports);
        if (value.StatusTimestamp is { } statusTimestamp) message.StatusTimestamp = Timestamp.FromDateTimeOffset(statusTimestamp);
        SetTimestamps(value.CreatedAt, value.UpdatedAt, created => message.CreatedAt = created, updated => message.UpdatedAt = updated);
        return message;
    }

    internal static ListSwarmNetworksResponse Map(this IReadOnlyList<SwarmNetworkResult> values) =>
        Add(new ListSwarmNetworksResponse(), values, static (response, value) => response.Networks.Add(value.Map()));
    internal static SwarmNetworkMessage Map(this SwarmNetworkResult value)
    {
        var message = new SwarmNetworkMessage
        {
            Id = value.Id, Name = value.Name, Scope = value.Scope, Driver = value.Driver,
            IsAttachable = value.IsAttachable, IsInternal = value.IsInternal, IsIngress = value.IsIngress,
            IsEncrypted = value.IsEncrypted, EnableIpv6 = value.EnableIPv6
        };
        message.Subnets.Add(value.Subnets); AddLabels(message.Labels, value.Labels);
        if (value.CreatedAt is { } createdAt) message.CreatedAt = Timestamp.FromDateTimeOffset(createdAt);
        return message;
    }

    internal static ListSwarmSecretsResponse Map(this IReadOnlyList<SwarmSecretResult> values) =>
        Add(new ListSwarmSecretsResponse(), values, static (response, value) => response.Secrets.Add(value.Map()));
    internal static SwarmSecretMessage Map(this SwarmSecretResult value)
    {
        var message = new SwarmSecretMessage { Id = value.Id, VersionIndex = checked((ulong)value.VersionIndex), Name = value.Name, Driver = value.Driver ?? string.Empty };
        AddLabels(message.Labels, value.Labels);
        SetTimestamps(value.CreatedAt, value.UpdatedAt, created => message.CreatedAt = created, updated => message.UpdatedAt = updated);
        return message;
    }

    internal static ListSwarmConfigsResponse Map(this IReadOnlyList<SwarmConfigResult> values) =>
        Add(new ListSwarmConfigsResponse(), values, static (response, value) => response.Configs.Add(value.Map()));
    internal static SwarmConfigMessage Map(this SwarmConfigResult value)
    {
        var message = new SwarmConfigMessage { Id = value.Id, VersionIndex = checked((ulong)value.VersionIndex), Name = value.Name, TemplatingDriver = value.TemplatingDriver ?? string.Empty };
        AddLabels(message.Labels, value.Labels);
        SetTimestamps(value.CreatedAt, value.UpdatedAt, created => message.CreatedAt = created, updated => message.UpdatedAt = updated);
        return message;
    }

    internal static SwarmLogsResponse Map(this SwarmLogsResult value)
    {
        var response = new SwarmLogsResponse { Truncated = value.Truncated };
        response.Lines.Add(value.Lines);
        return response;
    }

    internal static CreateSwarmServiceCommand Map(this CreateManagedSwarmServiceRequest request) =>
        new(
            Guid.Parse(request.OperationId),
            request.DockerName,
            request.Spec.Map(),
            request.Labels.ToDictionary(),
            NullIfEmpty(request.RegistryAuth));

    internal static UpdateSwarmServiceCommand Map(this UpdateManagedSwarmServiceRequest request) =>
        new(
            Guid.Parse(request.OperationId),
            request.ServiceId,
            checked((long)request.VersionIndex),
            request.Spec.Map(),
            request.Labels.ToDictionary(),
            NullIfEmpty(request.RegistryAuth));

    internal static DeleteSwarmServiceCommand Map(this DeleteManagedSwarmServiceRequest request) =>
        new(Guid.Parse(request.OperationId), request.ServiceId);

    internal static SwarmServiceMutationResponse Map(this SwarmServiceMutationResult value)
    {
        var response = new SwarmServiceMutationResponse
        {
            ServiceId = value.ServiceId ?? string.Empty
        };
        response.Warnings.Add(value.Warnings);
        return response;
    }

    private static SwarmServiceMutationSpec Map(this SwarmServiceMutationSpecMessage value) =>
        new(
            value.Image,
            value.SchedulingMode,
            value.HasReplicas ? value.Replicas : null,
            value.Command.ToArray(),
            value.Arguments.ToArray(),
            value.Environment.ToArray(),
            NullIfEmpty(value.User),
            NullIfEmpty(value.WorkingDirectory),
            value.HealthCheck is null ? null : new SwarmHealthCheckSpec(
                value.HealthCheck.Test.ToArray(),
                value.HealthCheck.HasIntervalNanoseconds ? value.HealthCheck.IntervalNanoseconds : null,
                value.HealthCheck.HasTimeoutNanoseconds ? value.HealthCheck.TimeoutNanoseconds : null,
                value.HealthCheck.HasRetries ? value.HealthCheck.Retries : null,
                value.HealthCheck.HasStartPeriodNanoseconds ? value.HealthCheck.StartPeriodNanoseconds : null),
            value.HasStopGracePeriodNanoseconds ? value.StopGracePeriodNanoseconds : null,
            value.Ports.Select(static port => new SwarmPortSpec(
                port.TargetPort,
                port.HasPublishedPort ? port.PublishedPort : null,
                port.Protocol,
                port.PublishMode)).ToArray(),
            value.NetworkIds.ToArray(),
            value.Mounts.Select(static mount => new SwarmMountSpec(
                mount.Kind, mount.Source, mount.Target, mount.ReadOnly)).ToArray(),
            value.Secrets.Select(static secret => new SwarmSecretReferenceSpec(
                secret.Id, secret.Name, secret.TargetName)).ToArray(),
            value.Configs.Select(static config => new SwarmConfigReferenceSpec(
                config.Id, config.Name, config.TargetName)).ToArray(),
            value.Resources is null ? null : new SwarmResourceSpec(
                value.Resources.HasLimitNanoCpus ? value.Resources.LimitNanoCpus : null,
                value.Resources.HasLimitMemoryBytes ? value.Resources.LimitMemoryBytes : null,
                value.Resources.HasReservationNanoCpus ? value.Resources.ReservationNanoCpus : null,
                value.Resources.HasReservationMemoryBytes ? value.Resources.ReservationMemoryBytes : null),
            value.PlacementConstraints.ToArray(),
            value.RestartPolicy is null ? null : new SwarmRestartPolicySpec(
                value.RestartPolicy.Condition,
                value.RestartPolicy.HasDelayNanoseconds ? value.RestartPolicy.DelayNanoseconds : null,
                value.RestartPolicy.HasMaximumAttempts ? value.RestartPolicy.MaximumAttempts : null,
                value.RestartPolicy.HasWindowNanoseconds ? value.RestartPolicy.WindowNanoseconds : null),
            value.UpdatePolicy is null ? null : new SwarmUpdatePolicySpec(
                value.UpdatePolicy.Parallelism,
                value.UpdatePolicy.HasDelayNanoseconds ? value.UpdatePolicy.DelayNanoseconds : null,
                value.UpdatePolicy.Order,
                value.UpdatePolicy.FailureAction),
            value.ForceUpdate);

    private static string? NullIfEmpty(string value) => string.IsNullOrEmpty(value) ? null : value;

    private static TResponse Add<TResponse, TValue>(TResponse response, IReadOnlyList<TValue> values, Action<TResponse, TValue> add)
    {
        foreach (var value in values) add(response, value);
        return response;
    }

    private static void AddLabels(Google.Protobuf.Collections.MapField<string, string> target, IReadOnlyDictionary<string, string> labels)
    {
        foreach (var (key, value) in labels) target.Add(key, value);
    }

    private static void SetTimestamps(
        DateTimeOffset? createdAt,
        DateTimeOffset? updatedAt,
        Action<Timestamp> setCreated,
        Action<Timestamp> setUpdated)
    {
        if (createdAt is { } created) setCreated(Timestamp.FromDateTimeOffset(created));
        if (updatedAt is { } updated) setUpdated(Timestamp.FromDateTimeOffset(updated));
    }
}
