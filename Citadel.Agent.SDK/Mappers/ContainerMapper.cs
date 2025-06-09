using Citadel.Agent.Common.V1;

namespace SDK.Mappers;

public static partial class ContainerMapper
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
            Created = container.Created.Value,
            Ports = { container.Ports.Map() },
            Stack = container.Labels.TryGetValue("com.docker.compose.project", out var stack) == true ? stack : null,
            Status = container.Status
            //Labels = container.Labels,
            //Mounts = container.Mounts,
            //Networks = container.Networks
        };
    }

    private static ContainerStateType Map(this ContainerSummaryState state)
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

    public static IEnumerable<PortMessage> Map(this IEnumerable<Port> ports)
    => ports.Select(Map);

    public static PortMessage Map(this Port port) 
        => new ()
        {
            IP = port.IP ?? "",
            PrivatePort = port.PrivatePort,
            PublicPort = port.PublicPort ?? 0,
            Type = port.Type.ToString()
        };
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
    public static Citadel.Agent.Common.V1.HostConfig Map(this HostConfig hostConfig)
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
    public static IEnumerable< Citadel.Agent.Common.V1.Mount> Map(this IEnumerable<Mount> mounts) => mounts.Select(Map);
    public static  Citadel.Agent.Common.V1.Mount Map(this Mount mount)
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
    public static  Citadel.Agent.Common.V1.VolumeOptions Map(this VolumeOptions volumeOptions) 
        => new ()
        {
            NoCopy = volumeOptions.NoCopy,
            Labels = { volumeOptions.Labels ?? new Dictionary<string, string>() },
            DriverConfig = volumeOptions.DriverConfig?.Map(),
            Subpath = volumeOptions.Subpath,
        };
    public static  Citadel.Agent.Common.V1.DriverConfig Map(this DriverConfig driverConfig)
        => new()
        {
            Name = driverConfig.Name,
            Options = { driverConfig.Options },
        };
    public static  Citadel.Agent.Common.V1.BindOptions Map(this BindOptions bindOptions) => new()
    {
        Propagation = bindOptions.Propagation.ToString(),
        NonRecursive = bindOptions.NonRecursive
    };
    public static IEnumerable< Citadel.Agent.Common.V1.Ulimits> Map(this IEnumerable<Ulimits> ulimits)
        => ulimits.Select(Map);
    public static  Citadel.Agent.Common.V1.Ulimits Map(this Ulimits ulimits)
        => new()
        {
            Hard = ulimits.Hard,
            Name = ulimits.Name,
            Soft = ulimits.Soft
        };
    public static  Citadel.Agent.Common.V1.LogConfig Map(this LogConfig logConfig)
        => new()
        {
            Config = { logConfig.Config ?? new Dictionary<string, string>() },
            Type = logConfig.Type?.ToString(),
        };
    public static  Citadel.Agent.Common.V1.RestartPolicy Map(this RestartPolicy restartPolicy)
        => new()
        {
            MaximumRetryCount = restartPolicy.MaximumRetryCount,
            Name = restartPolicy.Name?.ToString()
        };
    public static  Citadel.Agent.Common.V1.GraphDriverData Map(this DriverData graphDriverData)
        => new()
        {
            Data = { graphDriverData.Data ?? new Dictionary<string, string>() },
            Name = graphDriverData.Name
        };
    public static  Citadel.Agent.Common.V1.ContainerConfig Map(this ContainerConfig containerConfig)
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
    public static IEnumerable< Citadel.Agent.Common.V1.MountPoint> Map(this IEnumerable<MountPoint> mounts)
        => mounts.Select(Map);
    public static  Citadel.Agent.Common.V1.MountPoint Map (this MountPoint mount)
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
    public static  Citadel.Agent.Common.V1.ContainerState Map(this ContainerState containerState)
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
    public static  Citadel.Agent.Common.V1.NetworkSettings Map(this NetworkSettings networkSettings)
        => new()
        {
            Bridge = networkSettings.Bridge,
            SandboxID = networkSettings.SandboxID,
            HairpinMode = networkSettings.HairpinMode,
            LinkLocalIPv6Address = networkSettings.LinkLocalIPv6Address,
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
            MacAddress = networkSettings.MacAddress,
            Networks = { networkSettings.Networks?.Map() ?? [] }
        };
    public static IEnumerable<MapFieldPortBinding> Map(this PortMap ports)
    {
        foreach (var port in ports)
        {
            if (port.Value == null) continue;
            foreach (var binding in port.Value)
            {
                yield return new MapFieldPortBinding()
                {
                    Key = port.Key,
                    Value =
                    {
                        new  Citadel.Agent.Common.V1.PortBinding()
                        {
                            HostIP = binding.HostIp,
                            HostPort = binding.HostPort
                        }
                    }
                };
            }
        }
    }
    public static IEnumerable<MapFieldNetwork> Map(this IDictionary<string, EndpointSettings> networks)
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
    public static  Citadel.Agent.Common.V1.EndpointSettings Map(this EndpointSettings endpointSettings)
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
    public static IEnumerable< Citadel.Agent.Common.V1.Address> Map(this IEnumerable<Address> addresses) => addresses.Select(Map);
    public static  Citadel.Agent.Common.V1.Address Map(this Address address) => new()
    {
        Addr = address.Addr,
        PrefixLen = address.PrefixLen
    };
}
