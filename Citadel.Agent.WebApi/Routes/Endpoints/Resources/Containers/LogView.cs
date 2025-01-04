
namespace WebApi.Routes.Endpoints.Resources.Containers
{
    public sealed record LogView(string JobId)
    {
        internal static LogView Map(string jobId)
            => new(jobId);
    }
}
