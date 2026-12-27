using System.Text.Json;
using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// Writes the choice as a word ("all", "enemies", "player", "none"). Anything else in the file is read as the default,
/// so one unknown word does not cost the player the rest of their settings (decision 0020).
/// </summary>
internal sealed class HullBarChoiceConverter : JsonConverter<HullBarChoice>
{
    public override HullBarChoice Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
        {
            reader.Skip();
            return HullBarChoice.All;
        }

        var known = Enum.TryParse<HullBarChoice>(reader.GetString(), ignoreCase: true, out var choice) && Enum.IsDefined(choice);
        return known ? choice : HullBarChoice.All;
    }

    public override void Write(Utf8JsonWriter writer, HullBarChoice value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString().ToLowerInvariant());
    }
}
