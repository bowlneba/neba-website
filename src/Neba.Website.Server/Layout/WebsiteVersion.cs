using System.Reflection;

namespace Neba.Website.Server.Layout;

/// <summary>
/// The version both layouts show in their footer.
/// </summary>
internal static class WebsiteVersion
{
    // Strips the "+commit" build metadata the SDK appends.
    public static string Current { get; } = typeof(WebsiteVersion).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "unknown";
}