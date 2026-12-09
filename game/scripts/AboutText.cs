using System.Text;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Builds the About screen text: product, version, privacy statement, the game's license, the credits and Godot's license.
/// The long notices of Godot's third-party parts and of the .NET runtime are in a file next to the exe.
/// </summary>
public static class AboutText
{
    public static string Build(string version)
    {
        var text = new StringBuilder();
        text.AppendLine($"{LegalTexts.ProductName} {version}");
        text.AppendLine(LegalTexts.Description);
        text.AppendLine(LegalTexts.Copyright);
        text.AppendLine();
        text.AppendLine(LegalTexts.Privacy);
        TextSections.Append(text, "License", LegalTexts.GameLicense);
        TextSections.Append(text, "Credits", LegalTexts.Credits);
        TextSections.Append(text, "Godot Engine (MIT License)", Engine.GetLicenseText());
        TextSections.Append(text, "Third-party notices", LegalTexts.ThirdPartyPointer);
        return text.ToString();
    }
}
