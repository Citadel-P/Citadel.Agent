using SDK.Configurations;

namespace WebApi.Extensions;

internal static class IOptionInjectionExtensions
{
    /// <summary>
    /// Add IOptions configuration.
    /// </summary>
    public static void AddIOptionsFromConfiguration(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<JobConfiguration>(configuration.GetSection(nameof(JobConfiguration)));
    }
}