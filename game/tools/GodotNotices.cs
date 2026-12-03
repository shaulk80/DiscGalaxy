using System.Linq;
using System.Text;
using Godot;
using Godot.Collections;

namespace DiscGalaxy.Game.Tools;

/// <summary>
/// The notices of the Godot Engine this game runs on, read from the engine itself so they always match the
/// shipped version: Godot's license, each third-party part with its copyright holders, and every license text.
/// </summary>
public static class GodotNotices
{
    public static string Build()
    {
        var text = new StringBuilder();
        TextSections.Append(text, "Godot Engine (MIT License)", Engine.GetLicenseText());
        AppendThirdPartyParts(text);
        AppendLicenseTexts(text);
        return text.ToString();
    }

    private static void AppendThirdPartyParts(StringBuilder text)
    {
        var parts = new StringBuilder();
        foreach (var component in Engine.GetCopyrightInfo())
        {
            parts.AppendLine(component["name"].AsString());
            foreach (var part in component["parts"].AsGodotArray<Dictionary>())
            {
                var holders = part["copyright"].AsStringArray().Select(holder => $"  (c) {holder}");
                parts.AppendLine(string.Join("\n", holders));
                parts.AppendLine($"  License: {part["license"].AsString()}");
            }
        }

        TextSections.Append(text, "Parts of Godot Engine and their licenses", parts.ToString());
    }

    private static void AppendLicenseTexts(StringBuilder text)
    {
        var licenses = Engine.GetLicenseInfo();
        foreach (var name in licenses.Keys.Select(key => key.AsString()).Order())
        {
            TextSections.Append(text, $"License text: {name}", licenses[name].AsString());
        }
    }
}
