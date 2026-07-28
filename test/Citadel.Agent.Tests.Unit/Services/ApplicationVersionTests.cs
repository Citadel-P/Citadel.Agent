using Application.Services;

namespace Tests.Unit.Services;

public sealed class ApplicationVersionTests
{
    [Fact]
    public void AgentVersion_ShouldBeThreePartReleaseVersion()
    {
        Assert.Matches(@"^\d+\.\d+\.\d+$", ApplicationVersion.AgentVersion);
    }

    [Theory]
    [InlineData("1.0.0", "1.0.0")]
    [InlineData("1.0.0.11+dd591dd5a6", "1.0.0")]
    [InlineData("1.0.1-gdd591dd5a6", "1.0.1")]
    [InlineData("2.3.4-beta.1+abcdef123", "2.3.4")]
    [InlineData("1.0", "1.0.0")]
    [InlineData("invalid", "0.0.0")]
    [InlineData(null, "0.0.0")]
    public void GetAgentVersion_ShouldReturnThreePartReleaseVersion(
        string? informationalVersion,
        string expected)
    {
        Assert.Equal(expected, ApplicationVersion.GetAgentVersion(informationalVersion));
    }
}
