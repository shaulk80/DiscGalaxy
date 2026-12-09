using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

public class SoundCatalogTests
{
    private const string Valid = """
        { "sounds": [
          { "id": "autocannon", "volumeDb": -8, "pitchSpread": 0.06, "voices": 4 },
          { "id": "kill", "volumeDb": 0, "pitchSpread": 0, "voices": 1 }
        ] }
        """;

    [Fact]
    public void Valid_data_parses_and_finds_each_sound_by_its_id()
    {
        var parsed = SoundCatalog.Parse(Valid);

        Assert.True(parsed.IsSuccess, parsed.Error);
        Assert.Equal(new SoundParameters("autocannon", -8, 0.06, 4), parsed.Value!.Find("autocannon"));
        Assert.Null(parsed.Value.Find("hit"));
    }

    [Fact]
    public void The_game_data_file_has_every_sound_the_fight_asks_for()
    {
        var catalog = GameDataFiles.Read("sounds.json", SoundCatalog.Parse);

        Assert.All(FightSounds.Ids, id => Assert.NotNull(catalog.Find(id)));
    }

    [Theory]
    [InlineData("""{ "sounds": [] }""", "'sounds' must be a list")]
    [InlineData("""{ "sounds": [{ "id": "", "volumeDb": 0, "pitchSpread": 0, "voices": 1 }] }""", "'sounds[0].id' must be a text")]
    [InlineData("""{ "sounds": [{ "id": "a", "volumeDb": 0, "pitchSpread": -0.1, "voices": 1 }] }""", "'sounds[0].pitchSpread' must be a number from 0 to 0.5")]
    [InlineData("""{ "sounds": [{ "id": "a", "volumeDb": 0, "pitchSpread": 0.6, "voices": 1 }] }""", "'sounds[0].pitchSpread' must be a number from 0 to 0.5")]
    [InlineData("""{ "sounds": [{ "id": "a", "volumeDb": 0, "pitchSpread": 0, "voices": 0 }] }""", "'sounds[0].voices' must be a number of at least 1")]
    [InlineData("""{ "sounds": [{ "id": "a", "volumeDb": 0, "pitchSpread": 0, "voices": 1 }, { "id": "a", "volumeDb": 0, "pitchSpread": 0, "voices": 1 }] }""", "The id 'a' is used by more than one sound")]
    [InlineData("""{ "sounds": [{ "id": "a", "pitchSpread": 0, "voices": 1 }] }""", "Sound data is not valid JSON")]
    public void Bad_data_is_refused_with_a_message_naming_the_problem(string json, string expected)
    {
        var parsed = SoundCatalog.Parse(json);

        Assert.False(parsed.IsSuccess);
        Assert.Contains(expected, parsed.Error);
    }
}
