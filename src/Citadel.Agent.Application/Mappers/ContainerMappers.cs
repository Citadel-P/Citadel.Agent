using Citadel.Containers.V1;
using Citadel.Platforms.V1;
using Citadel.SharedModels.V1;
using Google.Protobuf.Collections;
using Hosting.DockerClient;
using Hosting.DockerClient.HttpClient;
using Hosting.DockerClient.Models.Containers;
using Hosting.DockerClient.Models.Platforms;

namespace Application.Mappers;

internal static class ContainerMappers
{
    private const string CitadelSystemLabel = "com.citadel.system";
    private const string CitadelSystemRoleLabel = "com.citadel.system-role";

    internal static IEnumerable<ContainerMessage> Map(this ICollection<ContainerSummary> containers)
    => containers.Select(Map);

    internal static ContainerMessage Map(this ContainerSummary container)
    {
        var isSystem = IsSystemContainer(container.Labels);
        return new ContainerMessage()
        {
            Id = container.Id,
            Name = container.Names.ElementAt(0),
            Image = container.Image,
            ImageID = container.ImageID,
            State = container.State?.Map() ?? ContainerStateType.Unknown,
            Created = container.Created ?? DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            Ports = { container.Ports.Map() },
            Stack = container.Labels.TryGetValue("com.docker.compose.project", out var stack) == true ? stack : null,
            StackId = GetStackId(container.Labels),
            IsSystem = isSystem,
            SystemRole = isSystem ? GetSystemRole(container.Labels) : null,
            HasCitadelOwnershipLabels = HasCitadelOwnershipLabels(container.Labels),
            IsSwarmTask = IsSwarmTask(container.Labels),
            Status = container.Status
            //Labels = container.Labels,
            //Mounts = container.Mounts,
            //Networks = container.Networks
        };
    }

    private static MapField<string, HostPortBindingList> Map(this ICollection<Port> ports)
    {
        var result = new MapField<string, HostPortBindingList>();
        foreach (var port in ports) 
        {
            var key = $"{port.PrivatePort}/{port.Type}";
            if (!result.TryGetValue(key, out var list))
            {
                var hostBindingList = new HostPortBindingList();
                result[key] = hostBindingList;
            }

            list.HostPortBinding.Add(new HostPortBinding() { HostIP = port.IP, HostPort = port.PublicPort.ToString() });
        }
        return result;
    }

    internal static ListContainersResponse Map(this IReadOnlyDictionary<string, ContainerResult> containers)
        => new()
        {
            Containers = { containers.ToDictionary(s => s.Key, s => s.Value.Map()) }
        };

    internal static ContainersStatsResponse Map(this IReadOnlyDictionary<string, ContainerStatResult> stats)
        => new()
        {
            Containers = { stats.ToDictionary(s => s.Key, s => s.Value.Map()) }
        };

    internal static ContainerMessage Map(this ContainerResult container)
    {
        return new ContainerMessage()
        {
            Id = container.Id,
            Name = container.Name ?? string.Empty,
            Image = container.Image ?? string.Empty,
            ImageID = container.ImageID ?? string.Empty,
            State = container.State?.Map() ?? ContainerStateType.Unknown,
            Created = container.Created ?? DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            Ports = { container.Ports?.Map() ?? [] },
            Stack = container.Stack ?? string.Empty,
            StackId = container.StackId?.ToString("D") ?? string.Empty,
            IsSystem = container.IsSystem,
            SystemRole = container.IsSystem ? container.SystemRole ?? string.Empty : string.Empty,
            HasCitadelOwnershipLabels = container.HasCitadelOwnershipLabels,
            IsSwarmTask = container.IsSwarmTask,
            Status = container.Status ?? string.Empty,
            ContainerStatMessage = container.ContainerStat?.Map() ?? new ContainerStatMessage()
        };
    }

    private static string GetStackId(IDictionary<string, string>? labels)
    {
        if (labels is null || !labels.TryGetValue("com.citadel.stack-id", out var value))
            return string.Empty;

        return Guid.TryParse(value, out var stackId)
            ? stackId.ToString("D")
            : string.Empty;
    }

    private static bool IsSystemContainer(IDictionary<string, string>? labels)
        => labels is not null
           && labels.TryGetValue(CitadelSystemLabel, out var value)
           && string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);

    private static bool HasCitadelOwnershipLabels(IDictionary<string, string>? labels)
        => labels?.Keys.Any(label =>
            label.StartsWith("com.citadel.", StringComparison.OrdinalIgnoreCase)
            || label.StartsWith("x-citadel.", StringComparison.OrdinalIgnoreCase)) == true;

    private static bool IsSwarmTask(IDictionary<string, string>? labels)
        => labels?.ContainsKey("com.docker.swarm.task.id") == true;

    private static string? GetSystemRole(IDictionary<string, string>? labels)
        => labels is not null && labels.TryGetValue(CitadelSystemRoleLabel, out var role)
            ? role
            : null;

    internal static MapField<string, HostPortBindingList> Map(this IDictionary<string, IReadOnlyList<PortBinding>>? ports)
    {
        if (ports == null) return new MapField<string, HostPortBindingList>();

        var result = new MapField<string, HostPortBindingList>();

        foreach (var port in ports)
        {
            var key = port.Key;

            if (!result.TryGetValue(key, out var list))
            {
                list = new HostPortBindingList();
                result[key] = list;
            }

            foreach (var binding in port.Value)
            {
                list.HostPortBinding.Add(new HostPortBinding
                {
                    HostIP = binding.HostIp,
                    HostPort = binding.HostPort
                });
            }
        }

        return result;
    }

    internal static MapField<string, HostPortBindingList> Map(this PortMap ports)
    {
        if (ports == null) return [];

        var result = new MapField<string, HostPortBindingList>();
        foreach (var port in ports)
        {
            var key = port.Key;
            if (!result.TryGetValue(key, out var list))
            {
                list = new HostPortBindingList();
                result[key] = list;
            }
            if (port.Value != null)
            {
                foreach (var binding in port.Value)
                {
                    list.HostPortBinding.Add(new HostPortBinding() { HostIP = binding.HostIp, HostPort = binding.HostPort });
                }
            }
        }
        return result;
    }

    internal static ContainerStatMessage Map(this ContainerStatResult stat)
    {
        return new ContainerStatMessage()
        {
            MemoryLimit = stat.MemoryLimit,
            MemoryActive = stat.MemoryActive,
            MemoryCache = stat.MemoryCache,
            CpuUsage = stat.CpuUsage,
            RxBytes = stat.RxBytes,
            TxBytes = stat.TxBytes,
        };
    }

    internal static DaemonEventResponse Map(this DaemonEventResult @event)
    {
        return @event switch
        {
            DaemonContainerResult containerEvent => containerEvent.Map(),
            DaemonImageResult imageEvent => imageEvent.Map(),
            DaemonVolumeResult volumeEvent => volumeEvent.Map(),
            DaemonNetworkResult networkEvent => networkEvent.Map(),
            DaemonResourceResult resourceEvent => resourceEvent.Map(),
            _ => throw new NotSupportedException($"Event type {@event.GetType().Name} is not supported")
        };
    }

    internal static DaemonEventResponse Map(this DaemonContainerResult result)
    {
        return new DaemonEventResponse
        {
            Scope = result.Scope.Map(),
            DaemonContainerEventResponse = new DaemonContainerEventResponse
            {
                Action = result.Action,
                ContainerId = result.ContainerId,
                Container = result.Container?.Map()
            }
        };
    }

    internal static DaemonEventResponse Map(this DaemonImageResult result)
    {
        return new DaemonEventResponse
        {
            Scope = result.Scope.Map(),
            DaemonImageEventResponse = new DaemonImageEventResponse
            {
                Action = result.Action,
                ImageId = result.ImageId,
                Image = result.Image?.Map()
            }
        };
    }

    internal static DaemonEventResponse Map(this DaemonVolumeResult result)
    {
        return new DaemonEventResponse
        {
            Scope = result.Scope.Map(),
            DaemonVolumeEventResponse = new DaemonVolumeEventResponse
            {
                Action = result.Action,
                VolumeId = result.VolumeId,
                Volume = result.Volume?.Map()
            }
        };
    }

    internal static DaemonEventResponse Map(this DaemonNetworkResult result)
    {
        return new DaemonEventResponse
        {
            Scope = result.Scope.Map(),
            DaemonNetworkEventResponse = new DaemonNetworkEventResponse
            {
                Action = result.Action,
                NetworkId = result.NetworkId,
                Network = result.Network?.Map()
            }
        };
    }

    internal static DaemonEventResponse Map(this DaemonResourceResult result) => new()
    {
        Scope = result.Scope.Map(),
        DaemonResourceEventResponse = new DaemonResourceEventResponse
        {
            Type = result.Type.Map(),
            Action = result.Action,
            ResourceId = result.ResourceId
        }
    };

    private static Citadel.Platforms.V1.DaemonEventScope Map(
        this Hosting.DockerClient.EventMessageScope scope) =>
        scope switch
        {
            Hosting.DockerClient.EventMessageScope.Local =>
                Citadel.Platforms.V1.DaemonEventScope.LocalScope,
            Hosting.DockerClient.EventMessageScope.Swarm =>
                Citadel.Platforms.V1.DaemonEventScope.SwarmScope,
            _ => Citadel.Platforms.V1.DaemonEventScope.UnknownScope
        };

    private static Citadel.Platforms.V1.EventMessageType Map(this Hosting.DockerClient.EventMessageType type)
    {
        return type switch
        {
            Hosting.DockerClient.EventMessageType.Config => Citadel.Platforms.V1.EventMessageType.Config,
            Hosting.DockerClient.EventMessageType.Container => Citadel.Platforms.V1.EventMessageType.Container,
            Hosting.DockerClient.EventMessageType.Image => Citadel.Platforms.V1.EventMessageType.Image,
            Hosting.DockerClient.EventMessageType.Network => Citadel.Platforms.V1.EventMessageType.Network,
            Hosting.DockerClient.EventMessageType.Volume => Citadel.Platforms.V1.EventMessageType.Volume,
            Hosting.DockerClient.EventMessageType.Builder => Citadel.Platforms.V1.EventMessageType.Builder,
            Hosting.DockerClient.EventMessageType.Node => Citadel.Platforms.V1.EventMessageType.Node,
            Hosting.DockerClient.EventMessageType.Daemon => Citadel.Platforms.V1.EventMessageType.Daemon,
            Hosting.DockerClient.EventMessageType.Plugin => Citadel.Platforms.V1.EventMessageType.Plugin,
            Hosting.DockerClient.EventMessageType.Secret => Citadel.Platforms.V1.EventMessageType.Secret,
            Hosting.DockerClient.EventMessageType.Service => Citadel.Platforms.V1.EventMessageType.Service,
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown event message type")
        };
    }

    internal static ContainerStateType Map(this ContainerSummaryState state)
    {
        return state switch
        {
            ContainerSummaryState.Created => ContainerStateType.Created,
            ContainerSummaryState.Running => ContainerStateType.Running,
            ContainerSummaryState.Paused => ContainerStateType.Paused,
            ContainerSummaryState.Restarting => ContainerStateType.Restarting,
            ContainerSummaryState.Exited => ContainerStateType.Exited,
            ContainerSummaryState.Dead => ContainerStateType.Dead,
            _ => ContainerStateType.Unknown
        };
    }

    private static ContainerStateType Map(this ContainerStateStatus state)
    {
        return state switch
        {
            ContainerStateStatus.Created => ContainerStateType.Created,
            ContainerStateStatus.Running => ContainerStateType.Running,
            ContainerStateStatus.Paused => ContainerStateType.Paused,
            ContainerStateStatus.Restarting => ContainerStateType.Restarting,
            ContainerStateStatus.Removing => ContainerStateType.Removing,
            ContainerStateStatus.Exited => ContainerStateType.Exited,
            ContainerStateStatus.Dead => ContainerStateType.Dead,
            _ => ContainerStateType.Unknown
        };
    }

    internal static InspectContainerResponse Map(this ContainerInspectResponse response)
    {
        return new InspectContainerResponse()
        {
            Id = response.Id,
            Name = response.Name,
            Image = response.Image,
            AppArmorProfile = response.AppArmorProfile,
            Args = { response.Args ?? [] },
            Created = response.Created,
            Config = response.Config?.Map(),
            Driver = response.Driver,
            ExecIDs = { response.ExecIDs ?? [] },
            GraphDriver = response.GraphDriver?.Map(),
            HostConfig = response.HostConfig?.Map(),
            HostnamePath = response.HostnamePath,
            HostsPath = response.HostsPath,
            LogPath = response.LogPath,
            MountLabel = response.MountLabel,
            Path = response.Path,
            SizeRw = response.SizeRw,
            Mounts = { response.Mounts?.Map() ?? [] },
            NetworkSettings = response.NetworkSettings?.Map(),
            ProcessLabel = response.ProcessLabel,
            ResolvConfPath = response.ResolvConfPath,
            RestartCount = response.RestartCount,
            SizeRootFs = response.SizeRootFs,
            Platform = response.Platform,
            State = response.State?.Map(),
        };
    }
    internal static Citadel.SharedModels.V1.HostConfig Map(this Hosting.DockerClient.HostConfig hostConfig)
        => new()
        {
            Annotations = { hostConfig.Annotations ?? new Dictionary<string, string>() },
            AutoRemove = hostConfig.AutoRemove,
            Binds = { hostConfig.Binds ?? [] },
            CapAdd = { hostConfig.CapAdd ?? [] },
            CapDrop = { hostConfig.CapDrop ?? [] },
            Cgroup = hostConfig.Cgroup,
            CgroupnsMode = hostConfig.CgroupnsMode?.ToString(),
            ConsoleSize = { hostConfig.ConsoleSize ?? [] },
            ContainerIDFile = hostConfig.ContainerIDFile,
            CpuCount = hostConfig.CpuCount,
            CpuPercent = hostConfig.CpuPercent,
            CpuPeriod = hostConfig.CpuPeriod,
            Dns = { hostConfig.Dns ?? [] },
            DnsOptions = { hostConfig.DnsOptions ?? [] },
            DnsSearch = { hostConfig.DnsSearch ?? [] },
            ExtraHosts = { hostConfig.ExtraHosts ?? [] },
            GroupAdd = { hostConfig.GroupAdd ?? [] },
            IOMaximumBandwidth = hostConfig.IOMaximumBandwidth,
            IpcMode = hostConfig.IpcMode,
            Isolation = hostConfig.Isolation?.ToString(),
            KernelMemoryTCP = hostConfig.KernelMemoryTCP,
            Links = { hostConfig.Links ?? [] },
            LogConfig = hostConfig.LogConfig?.Map(),
            MaskedPaths = { hostConfig.MaskedPaths ?? [] },
            Memory = hostConfig.Memory,
            MemoryReservation = hostConfig.MemoryReservation,
            MemorySwap = hostConfig.MemorySwap,
            MemorySwappiness = hostConfig.MemorySwappiness,
            NanoCpus = hostConfig.NanoCpus,
            NetworkMode = hostConfig.NetworkMode,
            OomScoreAdj = hostConfig.OomScoreAdj,
            PidMode = hostConfig.PidMode,
            PidsLimit = hostConfig.PidsLimit,
            PortBindings = { hostConfig.PortBindings?.Map() ?? [] },
            Privileged = hostConfig.Privileged,
            PublishAllPorts = hostConfig.PublishAllPorts,
            ReadonlyRootfs = hostConfig.ReadonlyRootfs,
            RestartPolicy = hostConfig.RestartPolicy.Map(),
            Runtime = hostConfig.Runtime,
            SecurityOpt = { hostConfig.SecurityOpt ?? [] },
            ShmSize = hostConfig.ShmSize ?? 0,
            StorageOpt = { hostConfig.StorageOpt ?? new Dictionary<string, string>() },
            Sysctls = { hostConfig.Sysctls ?? new Dictionary<string, string>() },
            Tmpfs = { hostConfig.Tmpfs ?? new Dictionary<string, string>() },
            Ulimits = { hostConfig.Ulimits?.Map() ?? [] },
            UsernsMode = hostConfig.UsernsMode,
            VolumesFrom = { hostConfig.VolumesFrom ?? [] },
            VolumeDriver = hostConfig.VolumeDriver,
            Mounts = { hostConfig.Mounts?.Map() ?? [] },
            ReadonlyPaths = { hostConfig.ReadonlyPaths ?? [] },
            UTSMode = hostConfig.UTSMode,
        };
    internal static IEnumerable< Citadel.SharedModels.V1.Mount> Map(this IEnumerable<Hosting.DockerClient.Mount> mounts) => mounts.Select(Map);
    internal static  Citadel.SharedModels.V1.Mount Map(this Hosting.DockerClient.Mount mount)
        => new()
        {
            Type = mount.Type?.ToString(),
            Source = mount.Source,
            Target = mount.Target,
            ReadOnly = mount.ReadOnly,
            Consistency = mount.Consistency,
            BindOptions = mount.BindOptions?.Map(),
            VolumeOptions = mount.VolumeOptions?.Map(),
        };
    internal static  Citadel.SharedModels.V1.VolumeOptions Map(this Hosting.DockerClient.VolumeOptions volumeOptions) 
        => new ()
        {
            NoCopy = volumeOptions.NoCopy,
            Labels = { volumeOptions.Labels ?? new Dictionary<string, string>() },
            DriverConfig = volumeOptions.DriverConfig?.Map(),
            Subpath = volumeOptions.Subpath,
        };
    internal static Citadel.SharedModels.V1.DriverConfig Map(this Hosting.DockerClient.DriverConfig driverConfig)
        => new()
        {
            Name = driverConfig.Name,
            Options = { driverConfig.Options },
        };
    internal static  Citadel.SharedModels.V1.BindOptions Map(this Hosting.DockerClient.BindOptions bindOptions) => new()
    {
        Propagation = bindOptions.Propagation.ToString(),
        NonRecursive = bindOptions.NonRecursive
    };
    internal static IEnumerable< Citadel.SharedModels.V1.Ulimits> Map(this IEnumerable<Hosting.DockerClient.Ulimits> ulimits)
        => ulimits.Select(Map);
    internal static  Citadel.SharedModels.V1.Ulimits Map(this Hosting.DockerClient.Ulimits ulimits)
        => new()
        {
            Hard = ulimits.Hard,
            Name = ulimits.Name,
            Soft = ulimits.Soft
        };
    internal static  Citadel.SharedModels.V1.LogConfig Map(this Hosting.DockerClient.LogConfig logConfig)
        => new()
        {
            Config = { logConfig.Config ?? new Dictionary<string, string>() },
            Type = logConfig.Type?.ToString(),
        };
    internal static  Citadel.SharedModels.V1.RestartPolicy Map(this Hosting.DockerClient.RestartPolicy restartPolicy)
        => new()
        {
            MaximumRetryCount = restartPolicy.MaximumRetryCount,
            Name = restartPolicy.Name?.ToString()
        };
    internal static  GraphDriverData Map(this DriverData graphDriverData)
        => new()
        {
            Data = { graphDriverData.Data ?? new Dictionary<string, string>() },
            Name = graphDriverData.Name
        };
    internal static  Citadel.SharedModels.V1.ContainerConfig Map(this Hosting.DockerClient.ContainerConfig containerConfig)
        => new()
        {
            AttachStderr = containerConfig.AttachStderr,
            AttachStdin = containerConfig.AttachStdin,
            AttachStdout = containerConfig.AttachStdout,
            Cmd = { containerConfig.Cmd ?? [] },
            Domainname = containerConfig.Domainname,
            Entrypoint = { containerConfig.Entrypoint ?? [] },
            Env = { containerConfig.Env ?? [] },
            ExposedPorts = { containerConfig.ExposedPorts?.Map() ?? [] },
            Hostname = containerConfig.Hostname,
            Image = containerConfig.Image,
            Labels = { containerConfig.Labels ?? new Dictionary<string, string>() },
            MacAddress = containerConfig.MacAddress,
            NetworkDisabled = containerConfig.NetworkDisabled,
            OnBuild = { containerConfig.OnBuild ?? [] },
            OpenStdin = containerConfig.OpenStdin,
            StdinOnce = containerConfig.StdinOnce,
            Tty = containerConfig.Tty,
            User = containerConfig.User,
            Volumes = { containerConfig.Volumes?.Map() ?? [] },
            WorkingDir = containerConfig.WorkingDir,
            StopSignal = containerConfig.StopSignal,
            StopTimeout = containerConfig.StopTimeout
        };
    internal static IEnumerable<string> Map(this IDictionary<string, EmptyStruct> pairs) => pairs.Select(s => s.Key);
    internal static IEnumerable< Citadel.SharedModels.V1.MountPoint> Map(this IEnumerable<Hosting.DockerClient.MountPoint> mounts)
        => mounts.Select(Map);
    internal static  Citadel.SharedModels.V1.MountPoint Map (this Hosting.DockerClient.MountPoint mount)
        => new()
        {
            Destination = mount.Destination,
            Driver = mount.Driver,
            Mode = mount.Mode,
            Name = mount.Name,
            Propagation = mount.Propagation,
            RW = mount.RW,
            Source = mount.Source,
            Type = mount.Type?.ToString()
        };
    internal static  Citadel.SharedModels.V1.ContainerState Map(this Hosting.DockerClient.ContainerState containerState)
        => new()
        {
            Dead = containerState.Dead,
            Error = containerState.Error,
            ExitCode = containerState.ExitCode,
            FinishedAt = containerState.FinishedAt,
            OOMKilled = containerState.OOMKilled,
            Paused = containerState.Paused,
            Pid = containerState.Pid,
            Restarting = containerState.Restarting,
            Running = containerState.Running,
            StartedAt = containerState.StartedAt,
            Status = containerState.Status?.Map() ?? ContainerStateType.Unknown,
        };
    internal static  Citadel.SharedModels.V1.NetworkSettings Map(this Hosting.DockerClient.NetworkSettings networkSettings)
        => new()
        {
            Bridge = networkSettings.Bridge ?? "",
            SandboxID = networkSettings.SandboxID,
            HairpinMode = networkSettings.HairpinMode,
            LinkLocalIPv6Address = networkSettings.LinkLocalIPv6Address ?? "",
            LinkLocalIPv6PrefixLen = networkSettings.LinkLocalIPv6PrefixLen,
            Ports = { networkSettings.Ports?.Map() ?? [] },
            SandboxKey = networkSettings.SandboxKey,
            SecondaryIPAddresses = { networkSettings.SecondaryIPAddresses?.Map() ?? [] },
            EndpointID = networkSettings.EndpointID,
            Gateway = networkSettings.Gateway,
            GlobalIPv6Address = networkSettings.GlobalIPv6Address,
            GlobalIPv6PrefixLen = networkSettings.GlobalIPv6PrefixLen,
            IpAddress = networkSettings.IPAddress,
            IpPrefixLen = networkSettings.IPPrefixLen,
            Ipv6Gateway = networkSettings.IPv6Gateway,
            MacAddress = networkSettings.MacAddress ?? "",
            Networks = { networkSettings.Networks?.Map() ?? [] }
        };

    internal static IEnumerable<MapFieldNetwork> Map(this IDictionary<string, Hosting.DockerClient.EndpointSettings> networks)
    {
        foreach (var network in networks)
        {
            yield return new MapFieldNetwork()
            {
                Key = network.Key,
                Value = network.Value?.Map()
            };
        }
    }
    internal static  Citadel.SharedModels.V1.EndpointSettings Map(this Hosting.DockerClient.EndpointSettings endpointSettings)
        => new ()
        {
            Aliases = { endpointSettings.Aliases ?? [] },
            EndpointID = endpointSettings.EndpointID,
            Gateway = endpointSettings.Gateway,
            GlobalIPv6Address = endpointSettings.GlobalIPv6Address,
            GlobalIPv6PrefixLen = endpointSettings.GlobalIPv6PrefixLen,
            IpAddress = endpointSettings.IPAddress,
            IpPrefixLen = endpointSettings.IPPrefixLen,
            Ipv6Gateway = endpointSettings.IPv6Gateway,
            Links = { endpointSettings.Links ?? [] },
            MacAddress = endpointSettings.MacAddress,
            NetworkID = endpointSettings.NetworkID
        };

    internal static Hosting.DockerClient.EndpointSettings Map(this Citadel.SharedModels.V1.EndpointSettings endPointsConfig)
        => new()
        {
            IPAMConfig = endPointsConfig.IPAMConfig?.Map(),
            Links = endPointsConfig.Links?.ToList() ?? [],
            NetworkID = endPointsConfig.NetworkID,
            EndpointID = endPointsConfig.EndpointID,
            Gateway = endPointsConfig.Gateway,
            IPAddress = endPointsConfig.IpAddress,
            IPPrefixLen = endPointsConfig.IpPrefixLen,
            IPv6Gateway = endPointsConfig.Ipv6Gateway,
            GlobalIPv6Address = endPointsConfig.GlobalIPv6Address,
            GlobalIPv6PrefixLen = endPointsConfig.GlobalIPv6PrefixLen,
            MacAddress = endPointsConfig.MacAddress,
            DNSNames = endPointsConfig.DNSNames?.ToList() ?? [],
            DriverOpts = endPointsConfig.DriverOpts?.ToDictionary(kv => kv.Key, kv => kv.Value) ?? []
        };

    internal static ContainerMount MapToCreateMount(this Citadel.SharedModels.V1.Mount mount)
        => new(
            Type: mount.Type?.ToLowerInvariant() switch
            {
                "bind" => ContainerMountType.Bind,
                "tmpfs" => ContainerMountType.Tmpfs,
                _ => ContainerMountType.Volume
            },
            Source: mount.Source,
            Target: mount.Target,
            ReadOnly: mount.ReadOnly ?? false);

    internal static Hosting.DockerClient.EndpointIPAMConfig Map(this Citadel.SharedModels.V1.EndpointIPAMConfig ipamConfig)
        => new()
        {
            IPv4Address = ipamConfig.Ipv4Address,
            IPv6Address = ipamConfig.Ipv6Address,
            LinkLocalIPs = ipamConfig.LinkLocalIPs?.ToList() ?? []
        };
    internal static IEnumerable< Citadel.SharedModels.V1.Address> Map(this IEnumerable<Hosting.DockerClient.Address> addresses) => addresses.Select(Map);
    internal static  Citadel.SharedModels.V1.Address Map(this Hosting.DockerClient.Address address) => new()
    {
        Addr = address.Addr,
        PrefixLen = address.PrefixLen
    };

    internal static RestartPolicyName Map(this Citadel.Containers.V1.RestartPolicy restartPolicy)
    {
        return restartPolicy switch
        {
            Citadel.Containers.V1.RestartPolicy.No => RestartPolicyName.No,
            Citadel.Containers.V1.RestartPolicy.OnFailure => RestartPolicyName.OnFailure,
            Citadel.Containers.V1.RestartPolicy.UnlessStopped => RestartPolicyName.UnlessStopped,
            Citadel.Containers.V1.RestartPolicy.Always => RestartPolicyName.Always,
            _ => RestartPolicyName.No
        };
    }
}
