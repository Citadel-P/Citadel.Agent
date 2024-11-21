using SDK;

namespace WebApi.Controllers.V1.Resources.Containers
{
    public sealed record LogView(string JobId)
    {
        internal static LogView Map(string jobId) 
            => new(jobId);
    }
}
