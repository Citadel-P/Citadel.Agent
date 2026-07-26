namespace Application.Services;

internal static class ApplicationVersion
{
    public static string AgentVersion { get; } = GetAgentVersion(ThisAssembly.AssemblyInformationalVersion);

    internal static string GetAgentVersion(string informationalVersion)
    {
        var numericVersion = informationalVersion.AsSpan();
        var suffixIndex = numericVersion.IndexOfAny('-', '+');
        if (suffixIndex >= 0)
            numericVersion = numericVersion[..suffixIndex];

        if (!Version.TryParse(numericVersion, out var version))
            return "0.0.0";

        return $"{version.Major}.{version.Minor}.{Math.Max(version.Build, 0)}";
    }
}
