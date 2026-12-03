using System.Reflection;

namespace DiscGalaxy.Core;

/// <summary>
/// The version shown to the player. It comes from &lt;Version&gt; in Directory.Build.props (the single place),
/// which the build writes into every assembly of the game.
/// </summary>
public static class ProductVersion
{
    public const string Unknown = "unknown";

    /// <summary>The version of this build, for example "0.1.0".</summary>
    public static string Current { get; } = Display(
        typeof(ProductVersion).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion);

    /// <summary>
    /// The informational version without build metadata ("0.1.0+3f2a1b9" becomes "0.1.0"); <see cref="Unknown"/> when there is none.
    /// </summary>
    public static string Display(string? informationalVersion)
    {
        if (string.IsNullOrWhiteSpace(informationalVersion))
        {
            return Unknown;
        }

        var metadataStart = informationalVersion.IndexOf('+');
        var version = metadataStart < 0 ? informationalVersion : informationalVersion[..metadataStart];
        return string.IsNullOrWhiteSpace(version) ? Unknown : version.Trim();
    }
}
