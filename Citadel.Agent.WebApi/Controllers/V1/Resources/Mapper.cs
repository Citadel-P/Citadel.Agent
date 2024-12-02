using Contracts.Broker.Models;
using Riok.Mapperly.Abstractions;
using WebApi.Controllers.V1.Resources.System;

namespace WebApi.Controllers.V1.Resources;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class Mapper
{
    [MapProperty(nameof(SystemInfoMessage.ID), nameof(SystemInfoView.DaemonId))]
    public static partial SystemInfoView Map(SystemInfoMessage systemInfo);
}
