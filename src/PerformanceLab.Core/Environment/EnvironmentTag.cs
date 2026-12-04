using System.Runtime.InteropServices;

namespace PerformanceLab.Core.Environment;

/// <summary>
/// A short, stable label for the machine class (for example "windows-x64" or "linux-x64").
/// Baselines are stored per tag because timings from different machines are not comparable.
/// </summary>
public static class EnvironmentTag
{
    public static string Current => $"{OsName()}-{RuntimeInformation.OSArchitecture.ToString().ToLowerInvariant()}";

    private static string OsName()
    {
        if (OperatingSystem.IsWindows())
        {
            return "windows";
        }

        if (OperatingSystem.IsLinux())
        {
            return "linux";
        }

        return OperatingSystem.IsMacOS() ? "macos" : "other";
    }
}
