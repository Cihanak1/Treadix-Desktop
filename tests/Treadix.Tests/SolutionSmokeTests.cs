using Xunit;

namespace Treadix.Tests;

public sealed class SolutionSmokeTests
{
    [Fact]
    public void Solution_Environment_Is_Net10()
    {
        Assert.True(Environment.Version.Major >= 10);
    }
}
