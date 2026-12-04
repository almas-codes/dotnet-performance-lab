using PerformanceLab.Core.Repository;

namespace PerformanceLab.Core.Tests;

public class RepositoryLocatorTests
{
    [Fact]
    public void TryFindRoot_From_Test_Output_Returns_Directory_Containing_Solution()
    {
        var root = RepositoryLocator.TryFindRoot(AppContext.BaseDirectory);

        Assert.NotNull(root);
        Assert.True(File.Exists(Path.Combine(root!, RepositoryLocator.SolutionFileName)));
    }

    [Fact]
    public void TryFindRoot_Returns_Null_When_No_Solution_Exists()
    {
        var isolated = Path.Combine(Path.GetTempPath(), "perflab-root-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(isolated);

        try
        {
            Assert.Null(RepositoryLocator.TryFindRoot(isolated));
        }
        finally
        {
            Directory.Delete(isolated, recursive: true);
        }
    }
}
