using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Agent.Server.Networks;
using Grpc.Core;
using Hosting.Extensions;
using Mediator;
using Microsoft.Extensions.Logging;
using SDK.Features.Networks.Commands;

namespace SDK.Services;

/// <summary>
/// Grpc service to manage docker networks
/// </summary>
internal class NetworksGrpcService(IMediator mediator, ILogger<NetworksGrpcService> logger) : Agent.Server.Networks.Networks.NetworksBase
{
    public override async Task<CreateNetworkReply> Create(CreateNetworkMessage request, ServerCallContext context)
    {
        var response = await mediator.Send(new CreateNetwork(request), context.CancellationToken);
        return GrpcEndpointHandlers.HandleResult(response, v => v);
    }
}
