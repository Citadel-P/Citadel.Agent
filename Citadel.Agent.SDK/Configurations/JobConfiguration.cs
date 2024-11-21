namespace SDK.Configurations;

public sealed class JobConfiguration
{
    /// <summary>
    /// Interval in which the <see cref="SystemInfoJob"/> is triggered (in seconds)
    /// </summary>
    public double SystemInfoInterval { get; init; } = 15;

    /// <summary>
    /// Interval in which the <see cref="ContainersInfoJob"/> is triggered (in seconds)
    /// </summary>
    public double ContainersInfoInterval { get; init; } = 5;
}