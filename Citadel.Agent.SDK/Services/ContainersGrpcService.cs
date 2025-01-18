using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Agent.Server.Containers;
using Grpc.Core;

namespace SDK.Services;

/// <summary>
/// Grpc service for containers
/// </summary>
internal class ContainersGrpcService : Containers.ContainersBase
{
    public override Task<ContainersListReply> ListContainers(ContainersListMessage request, ServerCallContext context)
    {
        return base.ListContainers(request, context);
    }
}
