using PerformanceLab.Core.Environment;

namespace PerformanceLab.Core.Tests;

public class EnvironmentTagTests
{
    [Fact]
    public void Current_Is_Lowercase_Os_And_Architecture()
    {
        var tag = EnvironmentTag.Current;

        Assert.Matches("^[a-z]+-[a-z0-9]+$", tag);
    }
}
