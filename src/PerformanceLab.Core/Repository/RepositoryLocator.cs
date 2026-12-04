namespace PerformanceLab.Core.Repository;

/// <summary>Finds the repository root by walking up from a directory to the solution file.</summary>
public static class RepositoryLocator
{
    public const string SolutionFileName = "dotnet-performance-lab.slnx";

    public static string? TryFindRoot(string startDirectory)
    {
        var directory = new DirectoryInfo(Path.GetFullPath(startDirectory));
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, SolutionFileName)))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        return null;
    }
}
