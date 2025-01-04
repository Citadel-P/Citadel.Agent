using WebApi.Routes.Endpoints;
using WebApi.Routes.Endpoints.Resources.Containers;
using WebApi.Routes.Endpoints.Resources.System;

namespace WebApi.Routes;

public static class PublicEndpoints
{
    const string ContainersName = nameof(Containers);
    const string SystemName = "System";

    public static void MapPublicEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/v1").WithGroupName("v1");
        {
            var containers= group.MapGroup("/containers").WithTags(ContainersName);
            {
                containers.MapGet("list", Containers.List)
                     .WithSummary("Returns a list of containers")
                     .Produces<IEnumerable<SDK.ContainerSummary>>()
                     .ProducesValidationProblem()
                     .ProducesProblem(StatusCodes.Status404NotFound)
                     .ProducesProblem(StatusCodes.Status403Forbidden)
                     .ProducesProblem(StatusCodes.Status401Unauthorized)
                     .WithName(ContainersName + "_" + nameof(Containers.List));

                containers.MapPost("logs/stream", Containers.StreamContainerLogs)
                     .WithSummary("Request to (start/stop) stream container logs")
                     .Produces<LogView>()
                     .ProducesValidationProblem()
                     .ProducesProblem(StatusCodes.Status404NotFound)
                     .ProducesProblem(StatusCodes.Status403Forbidden)
                     .ProducesProblem(StatusCodes.Status401Unauthorized)
                     .WithName(ContainersName + "_" + nameof(Containers.StreamContainerLogs));

                containers.MapPatch("start", Containers.StartContainers)
                     .WithSummary("Start a container(s)")
                     .Produces(StatusCodes.Status204NoContent)
                     .ProducesValidationProblem()
                     .ProducesProblem(StatusCodes.Status404NotFound)
                     .ProducesProblem(StatusCodes.Status403Forbidden)
                     .ProducesProblem(StatusCodes.Status401Unauthorized)
                     .WithName(ContainersName + "_" + nameof(Containers.StartContainers));

                containers.MapPatch("stop", Containers.StopContainers)
                     .WithSummary("Stop a container(s)")
                     .Produces(StatusCodes.Status204NoContent)
                     .ProducesValidationProblem()
                     .ProducesProblem(StatusCodes.Status404NotFound)
                     .ProducesProblem(StatusCodes.Status403Forbidden)
                     .ProducesProblem(StatusCodes.Status401Unauthorized)
                     .WithName(ContainersName + "_" + nameof(Containers.StopContainers));

                containers.MapPatch("pause", Containers.PauseContainers)
                     .WithSummary("Pause a container(s)")
                     .Produces(StatusCodes.Status204NoContent)
                     .ProducesValidationProblem()
                     .ProducesProblem(StatusCodes.Status404NotFound)
                     .ProducesProblem(StatusCodes.Status403Forbidden)
                     .ProducesProblem(StatusCodes.Status401Unauthorized)
                     .WithName(ContainersName + "_" + nameof(Containers.PauseContainers));

                containers.MapPatch("unpause", Containers.UnpauseContainers)
                     .WithSummary("Unpause a container(s)")
                     .Produces(StatusCodes.Status204NoContent)
                     .ProducesValidationProblem()
                     .ProducesProblem(StatusCodes.Status404NotFound)
                     .ProducesProblem(StatusCodes.Status403Forbidden)
                     .ProducesProblem(StatusCodes.Status401Unauthorized)
                     .WithName(ContainersName + "_" + nameof(Containers.UnpauseContainers));

                containers.MapPatch("restart", Containers.RestartContainers)
                     .WithSummary("Restart a container(s)")
                     .Produces(StatusCodes.Status204NoContent)
                     .ProducesValidationProblem()
                     .ProducesProblem(StatusCodes.Status404NotFound)
                     .ProducesProblem(StatusCodes.Status403Forbidden)
                     .ProducesProblem(StatusCodes.Status401Unauthorized)
                     .WithName(ContainersName + "_" + nameof(Containers.RestartContainers));

                containers.MapPatch("delete", Containers.DeleteContainers)
                     .WithSummary("Delete a container(s)")
                     .Produces(StatusCodes.Status204NoContent)
                     .ProducesValidationProblem()
                     .ProducesProblem(StatusCodes.Status404NotFound)
                     .ProducesProblem(StatusCodes.Status403Forbidden)
                     .ProducesProblem(StatusCodes.Status401Unauthorized)
                     .WithName(ContainersName + "_" + nameof(Containers.DeleteContainers));
            }

            var system = group.MapGroup("/system").WithTags(SystemName);
            {
                system.MapGet("info", SystemEndpoint.GetSystemInfo)
                     .WithSummary("Returns the system info")
                     .Produces<SystemInfoView>()
                     .ProducesValidationProblem()
                     .ProducesProblem(StatusCodes.Status404NotFound)
                     .ProducesProblem(StatusCodes.Status403Forbidden)
                     .ProducesProblem(StatusCodes.Status401Unauthorized)
                     .WithName(ContainersName + "_" + nameof(SystemEndpoint.GetSystemInfo));
            }
        }
    }
}
