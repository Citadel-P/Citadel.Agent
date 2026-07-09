using Application.Mappers;
using Citadel.Stacks.V1;
using Grpc.Core;
using Hosting.DockerClient.Services;

namespace Application.Services;

internal class StackGrpcService(IStackService stackService) : StackService.StackServiceBase
{
    public override async Task Apply(
        StackApplyRequest request,
        IServerStreamWriter<StackApplyResponse> responseStream,
        ServerCallContext context)
    {
        await foreach (var result in stackService.ApplyStreamAsync(request.Map(), context.CancellationToken))
            await responseStream.WriteAsync(result.Map(), context.CancellationToken);
    }
}
