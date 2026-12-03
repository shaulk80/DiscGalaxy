using System.Text;

namespace DiscGalaxy.Game;

/// <summary>Plain-text sections with a rule and a heading, shared by the About screen and the third-party notices.</summary>
public static class TextSections
{
    private const string SectionRule = "────────────────────────";

    public static void Append(StringBuilder text, string heading, string body)
    {
        text.AppendLine();
        text.AppendLine(SectionRule);
        text.AppendLine(heading);
        text.AppendLine();
        text.AppendLine(body.Trim());
    }
}
