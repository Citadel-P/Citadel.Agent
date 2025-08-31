using Citadel.Agent.Common.V1;
using Citadel.Agent.Containers.V1;
using Citadel.Agent.Platforms.V1;
using Google.Protobuf.Collections;
using Hosting.DockerClient;
using Hosting.DockerClient.HttpClient;
using Hosting.DockerClient.Models.Containers;
using Hosting.DockerClient.Models.Platforms;

namespace Application.Mappers;

internal static class ContainerMappers
{
    public static IEnumerable<ContainerMessage> Map(this ICollection<ContainerSummary> containers)
    => containers.Select(Map);

    public static ContainerMessage Map(this ContainerSummary container)
    {
        return new ContainerMessage()
        {
            Id = container.Id,
            Name = container.Names.ElementAt(0),
            Image = container.Image,
            State = container.State?.Map() ?? ContainerStateType.Unknown,
            Created = container.Created ?? DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            Ports = { container.Ports.Map() },
            Stack = container.Labels.TryGetValue("com.docker.compose.project", out var stack) == true ? stack : null,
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

    public static ListContainersResponse Map(this IReadOnlyDictionary<string, ContainerResult> containers)
        => new()
        {
            Containers = { containers.ToDictionary(s => s.Key, s => s.Value.Map()) }
        };

    public static ContainersStatsResponse Map(this IReadOnlyDictionary<string, ContainerStatResult> stats)
        => new()
        {
            Containers = { stats.ToDictionary(s => s.Key, s => s.Value.Map()) }
        };

    public static ContainerMessage Map(this ContainerResult container)
    {
        return new ContainerMessage()
        {
            Id = container.Id,
            Name = container.Name ?? string.Empty,
            Image = container.Image ?? string.Empty,
            State = container.State?.Map() ?? ContainerStateType.Unknown,
            Created = container.Created ?? DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            Ports = { container.Ports?.Map() ?? [] },
            Stack = container.Stack ?? string.Empty,
            Status = container.Status ?? string.Empty,
        };
    }

    public static MapField<string, HostPortBindingList> Map(this IDictionary<string, IReadOnlyList<PortBinding>>? ports)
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

    public static MapField<string, HostPortBindingList> Map(this PortMap ports)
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
            foreach (var binding in port.Value)
            {
                list.HostPortBinding.Add(new HostPortBinding() { HostIP = binding.HostIp, HostPort = binding.HostPort });
            }
        }
        return result;
    }


    public static void Map(ContainerResult container, ContainerMessage destination, ContainerStatMessage statsDestination)
    {
        if (container.ContainerStat != null)
        {
            Map(container.ContainerStat, statsDestination);
        }
        var portMappings = container.Ports?.Map();
        if (portMappings != null)
        {
            foreach (var port in portMappings)
            {
                if (!destination.Ports.TryGetValue(port.Key, out HostPortBindingList? value))
                {
                    destination.Ports[port.Key] = port.Value;
                }
                else
                {
                    value.HostPortBinding.AddRange(port.Value.HostPortBinding);
                }
            }
        }
        
        destination.Id = container.Id;
        destination.Name = container.Name ?? string.Empty;
        destination.Image = container.Image ?? string.Empty;
        destination.State = container.State?.Map() ?? ContainerStateType.Unknown;
        destination.Created = container.Created ?? DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        destination.Stack = container.Stack ?? string.Empty;
        destination.Status = container.Status ?? string.Empty;
        destination.ContainerStatMessage = statsDestination;
    }

    public static ContainerStatMessage Map(this ContainerStatResult container, ContainerStatMessage destination)
    {
        destination.MemoryLimit = container.MemoryLimit;
        destination.MemoryActive = container.MemoryActive;
        destination.MemoryCache = container.MemoryCache;
        destination.CpuUsage = container.CpuUsage;
        destination.RxBytes = container.RxBytes;
        destination.TxBytes = container.TxBytes;
        
        return destination;
    }

    public static ContainerStatMessage Map(this ContainerStatResult stat)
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

    public static DaemonEventResponse Map(this DaemonEventResult daemonEvent)
    {
        return new DaemonEventResponse()
        {
            Id = daemonEvent.Id,
            Action = daemonEvent.Action,
            ContainerId = daemonEvent.ContainerId,
            EventMessageType = daemonEvent.Type.Map(),
            Container = daemonEvent.Container.Map(),
        };
    }

    private static Citadel.Agent.Platforms.V1.EventMessageType Map(this Hosting.DockerClient.EventMessageType type)
    {
        return type switch
        {
            Hosting.DockerClient.EventMessageType.Config => Citadel.Agent.Platforms.V1.EventMessageType.Config,
            Hosting.DockerClient.EventMessageType.Container => Citadel.Agent.Platforms.V1.EventMessageType.Container,
            Hosting.DockerClient.EventMessageType.Image => Citadel.Agent.Platforms.V1.EventMessageType.Image,
            Hosting.DockerClient.EventMessageType.Network => Citadel.Agent.Platforms.V1.EventMessageType.Network,
            Hosting.DockerClient.EventMessageType.Volume => Citadel.Agent.Platforms.V1.EventMessageType.Volume,
            Hosting.DockerClient.EventMessageType.Builder => Citadel.Agent.Platforms.V1.EventMessageType.Builder,
            Hosting.DockerClient.EventMessageType.Node => Citadel.Agent.Platforms.V1.EventMessageType.Node,
            Hosting.DockerClient.EventMessageType.Daemon => Citadel.Agent.Platforms.V1.EventMessageType.Daemon,
            Hosting.DockerClient.EventMessageType.Plugin => Citadel.Agent.Platforms.V1.EventMessageType.Plugin,
            Hosting.DockerClient.EventMessageType.Secret => Citadel.Agent.Platforms.V1.EventMessageType.Secret,
            Hosting.DockerClient.EventMessageType.Service => Citadel.Agent.Platforms.V1.EventMessageType.Service,
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown event message type")
        };
    }

    public static ContainerStateType Map(this ContainerSummaryState state)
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

    public static InspectContainerResponse Map(this ContainerInspectResponse response)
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
    public static Citadel.Agent.Common.V1.HostConfig Map(this Hosting.DockerClient.HostConfig hostConfig)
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
    public static IEnumerable< Citadel.Agent.Common.V1.Mount> Map(this IEnumerable<Hosting.DockerClient.Mount> mounts) => mounts.Select(Map);
    public static  Citadel.Agent.Common.V1.Mount Map(this Hosting.DockerClient.Mount mount)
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
    public static  Citadel.Agent.Common.V1.VolumeOptions Map(this Hosting.DockerClient.VolumeOptions volumeOptions) 
        => new ()
        {
            NoCopy = volumeOptions.NoCopy,
            Labels = { volumeOptions.Labels ?? new Dictionary<string, string>() },
            DriverConfig = volumeOptions.DriverConfig?.Map(),
            Subpath = volumeOptions.Subpath,
        };
    public static  Citadel.Agent.Common.V1.DriverConfig Map(this Hosting.DockerClient.DriverConfig driverConfig)
        => new()
        {
            Name = driverConfig.Name,
            Options = { driverConfig.Options },
        };
    public static  Citadel.Agent.Common.V1.BindOptions Map(this Hosting.DockerClient.BindOptions bindOptions) => new()
    {
        Propagation = bindOptions.Propagation.ToString(),
        NonRecursive = bindOptions.NonRecursive
    };
    public static IEnumerable< Citadel.Agent.Common.V1.Ulimits> Map(this IEnumerable<Hosting.DockerClient.Ulimits> ulimits)
        => ulimits.Select(Map);
    public static  Citadel.Agent.Common.V1.Ulimits Map(this Hosting.DockerClient.Ulimits ulimits)
        => new()
        {
            Hard = ulimits.Hard,
            Name = ulimits.Name,
            Soft = ulimits.Soft
        };
    public static  Citadel.Agent.Common.V1.LogConfig Map(this Hosting.DockerClient.LogConfig logConfig)
        => new()
        {
            Config = { logConfig.Config ?? new Dictionary<string, string>() },
            Type = logConfig.Type?.ToString(),
        };
    public static  Citadel.Agent.Common.V1.RestartPolicy Map(this Hosting.DockerClient.RestartPolicy restartPolicy)
        => new()
        {
            MaximumRetryCount = restartPolicy.MaximumRetryCount,
            Name = restartPolicy.Name?.ToString()
        };
    public static  GraphDriverData Map(this DriverData graphDriverData)
        => new()
        {
            Data = { graphDriverData.Data ?? new Dictionary<string, string>() },
            Name = graphDriverData.Name
        };
    public static  Citadel.Agent.Common.V1.ContainerConfig Map(this Hosting.DockerClient.ContainerConfig containerConfig)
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
            WorkingDir = containerConfig.WorkingDir
        };
    public static IEnumerable<string> Map(this IDictionary<string, EmptyStruct> pairs) => pairs.Select(s => s.Key);
    public static IEnumerable< Citadel.Agent.Common.V1.MountPoint> Map(this IEnumerable<Hosting.DockerClient.MountPoint> mounts)
        => mounts.Select(Map);
    public static  Citadel.Agent.Common.V1.MountPoint Map (this Hosting.DockerClient.MountPoint mount)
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
    public static  Citadel.Agent.Common.V1.ContainerState Map(this Hosting.DockerClient.ContainerState containerState)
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
    public static  Citadel.Agent.Common.V1.NetworkSettings Map(this Hosting.DockerClient.NetworkSettings networkSettings)
        => new()
        {
            Bridge = networkSettings.Bridge,
            SandboxID = networkSettings.SandboxID,
            HairpinMode = networkSettings.HairpinMode,
            LinkLocalIPv6Address = networkSettings.LinkLocalIPv6Address,
            LinkLocalIPv6PrefixLen = networkSettings.LinkLocalIPv6PrefixLen,
            Ports = { networkSettings.Ports?.Map() },
            SandboxKey = networkSettings.SandboxKey,
            SecondaryIPAddresses = { networkSettings.SecondaryIPAddresses?.Map() ?? [] },
            EndpointID = networkSettings.EndpointID,
            Gateway = networkSettings.Gateway,
            GlobalIPv6Address = networkSettings.GlobalIPv6Address,
            GlobalIPv6PrefixLen = networkSettings.GlobalIPv6PrefixLen,
            IpAddress = networkSettings.IPAddress,
            IpPrefixLen = networkSettings.IPPrefixLen,
            Ipv6Gateway = networkSettings.IPv6Gateway,
            MacAddress = networkSettings.MacAddress,
            Networks = { networkSettings.Networks?.Map() ?? [] }
        };

    public static IEnumerable<MapFieldNetwork> Map(this IDictionary<string, Hosting.DockerClient.EndpointSettings> networks)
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
    public static  Citadel.Agent.Common.V1.EndpointSettings Map(this Hosting.DockerClient.EndpointSettings endpointSettings)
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

    public static Hosting.DockerClient.EndpointSettings Map(this Citadel.Agent.Common.V1.EndpointSettings endPointsConfig)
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

    public static Hosting.DockerClient.EndpointIPAMConfig Map(this Citadel.Agent.Common.V1.EndpointIPAMConfig ipamConfig)
        => new()
        {
            IPv4Address = ipamConfig.Ipv4Address,
            IPv6Address = ipamConfig.Ipv6Address,
            LinkLocalIPs = ipamConfig.LinkLocalIPs?.ToList() ?? []
        };
    public static IEnumerable< Citadel.Agent.Common.V1.Address> Map(this IEnumerable<Hosting.DockerClient.Address> addresses) => addresses.Select(Map);
    public static  Citadel.Agent.Common.V1.Address Map(this Hosting.DockerClient.Address address) => new()
    {
        Addr = address.Addr,
        PrefixLen = address.PrefixLen
    };

    public static RestartPolicyName Map(this Citadel.Agent.Containers.V1.RestartPolicy restartPolicy)
    {
        return restartPolicy switch
        {
            Citadel.Agent.Containers.V1.RestartPolicy.No => RestartPolicyName.No,
            Citadel.Agent.Containers.V1.RestartPolicy.OnFailure => RestartPolicyName.OnFailure,
            Citadel.Agent.Containers.V1.RestartPolicy.UnlessStopped => RestartPolicyName.UnlessStopped,
            Citadel.Agent.Containers.V1.RestartPolicy.Always => RestartPolicyName.Always,
            _ => RestartPolicyName.No
        };
    }
}
