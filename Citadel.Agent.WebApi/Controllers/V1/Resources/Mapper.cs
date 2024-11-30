using Contracts.Broker.Models;
using Riok.Mapperly.Abstractions;
using SDK;
using WebApi.Controllers.V1.Resources.System;

namespace WebApi.Controllers.V1.Resources;

[Mapper]
public static partial class Mapper
{
    public static partial SystemInfoView Map(SystemInfoMessage systemInfo);
}
