#nullable enable
using System.Reflection;

namespace WhereAreWe.Wpf;

internal static class CompanionBuild
{
    internal static string DisplayVersion { get; } = ReadVersion(typeof(CompanionBuild).Assembly);
    internal static bool IsLocalTest => DisplayVersion.EndsWith("-test", StringComparison.OrdinalIgnoreCase) ||
        DisplayVersion.Contains("-test.", StringComparison.OrdinalIgnoreCase);

    private static string ReadVersion(Assembly assembly)
    {
        var informational = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        return informational?.Split('+', 2)[0] ?? assembly.GetName().Version?.ToString(3) ?? "–";
    }
}
