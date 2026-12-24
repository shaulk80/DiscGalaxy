using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

public class SoundCatalogTests
{
    private const string Valid = """
        { "heavyRoundDamage": 20, "hearingDistance": 2000, "sounds": [
          { "id": "autocannon", "volumeDb": -8, "pitchSpread": 0.06, "voices": 4 },
          { "id": "beam", "volumeDb": -10, "pitchSpread": 0, "voices": 1, "loop": true },
          { "id": "kill", "volumeDb": 0, "pitchSpread": 0, "voices": 1, "positional": true }
        ] }
        """;

    private const string Sound = """{ "id": "a", "volumeDb": 0, "pitchSpread": 0, "voices": 1 }""";

    [Fact]
    public void Valid_data_parses_and_finds_each_sound_by_its_id()
    {
        var parsed = SoundCatalog.Parse(Valid);

        Assert.True(parsed.IsSuccess, parsed.Error);
        Assert.Equal(new SoundParameters("autocannon", -8, 0.06, 4), parsed.Value!.Find("autocannon"));
        Assert.Equal(new SoundParameters("beam", -10, 0, 1, Loop: true), parsed.Value.Find("beam"));
        Assert.Equal(new SoundParameters("kill", 0, 0, 1, Positional: true), parsed.Value.Find("kill"));
        Assert.Null(parsed.Value.Find("hit"));
        Assert.Equal(20, parsed.Value.HeavyRoundDamage);
        Assert.Equal(2000, parsed.Value.HearingDistance);
    }

    [Fact]
    public void The_game_data_file_has_every_sound_the_fight_asks_for_and_loops_the_loops()
    {
        var catalog = GameDataFiles.Read("sounds.json", SoundCatalog.Parse);

        Assert.All(FightSounds.Ids, id => Assert.NotNull(catalog.Find(id)));
        Assert.All(FightSounds.Loops, id => Assert.True(catalog.Find(id)!.Loop, $"'{id}' must loop."));
    }

    [Fact]
    public void The_game_data_file_has_every_sound_a_weapon_names_looping_only_a_held_beams()
    {
        var catalog = GameDataFiles.Read("sounds.json", SoundCatalog.Parse);
        var naming = GameDataFiles.Weapons().Weapons.Where(weapon => weapon.Sound is not null).ToList();

        Assert.Contains(naming, weapon => weapon.IsHeldBeam);
        Assert.Contains(naming, weapon => !weapon.IsHeldBeam);
        Assert.All(naming, weapon => Assert.True(
            catalog.Find(weapon.Sound!)?.Loop == weapon.IsHeldBeam,
            $"'{weapon.Sound}' must be in the sound data and {(weapon.IsHeldBeam ? "loop" : "not loop")}."));
    }

    private static IReadOnlyList<CrossbeamPart> Beams()
    {
        return [.. GameDataFiles.Enemies().Enemies.SelectMany(kind => kind.Phases).Select(phase => phase.Crossbeam).OfType<CrossbeamPart>()];
    }

    [Fact]
    public void The_game_data_file_loops_the_sound_of_a_beam_between_enemies()
    {
        var catalog = GameDataFiles.Read("sounds.json", SoundCatalog.Parse);

        Assert.NotEmpty(Beams());
        Assert.All(Beams(), beam => Assert.True(catalog.Find(beam.Sound) is { Loop: true }, $"'{beam.Sound}' must be in the sound data and loop."));
    }

    [Fact]
    public void The_game_data_file_has_every_sound_an_enemys_weapon_names_heard_from_where_it_is()
    {
        var catalog = GameDataFiles.Read("sounds.json", SoundCatalog.Parse);
        var named = GameDataFiles.Enemies().Enemies.SelectMany(kind => new[] { kind.FiringCycle?.Sound, kind.FiringCycle?.WindUpSound }).Concat(Beams().Select(beam => beam.WindUpSound)).OfType<string>().ToList();

        Assert.NotEmpty(named);
        Assert.All(named, id => Assert.True(catalog.Find(id) is { Loop: false, Positional: true }, $"'{id}' must be in the sound data, positional and not loop."));
    }

    [Theory]
    [InlineData("""{ "heavyRoundDamage": 20, "hearingDistance": 2000, "sounds": [] }""", "'sounds' must be a list")]
    [InlineData("""{ "heavyRoundDamage": 20, "hearingDistance": 2000, "sounds": [{ "id": "", "volumeDb": 0, "pitchSpread": 0, "voices": 1 }] }""", "'sounds[0].id' must be a text")]
    [InlineData("""{ "heavyRoundDamage": 20, "hearingDistance": 2000, "sounds": [{ "id": "a", "volumeDb": 0, "pitchSpread": -0.1, "voices": 1 }] }""", "'sounds[0].pitchSpread' must be a number from 0 to 0.5")]
    [InlineData("""{ "heavyRoundDamage": 20, "hearingDistance": 2000, "sounds": [{ "id": "a", "volumeDb": 0, "pitchSpread": 0.6, "voices": 1 }] }""", "'sounds[0].pitchSpread' must be a number from 0 to 0.5")]
    [InlineData("""{ "heavyRoundDamage": 20, "hearingDistance": 2000, "sounds": [{ "id": "a", "volumeDb": 0, "pitchSpread": 0, "voices": 0 }] }""", "'sounds[0].voices' must be a number of at least 1")]
    [InlineData("""{ "heavyRoundDamage": 20, "hearingDistance": 2000, "sounds": [{ "id": "a", "volumeDb": 0, "pitchSpread": 0, "voices": 1, "loop": true, "positional": true }] }""", "'sounds[0]' loops, so it cannot be positional")]
    [InlineData("""{ "heavyRoundDamage": 20, "hearingDistance": 2000, "sounds": [{ "id": "a", "pitchSpread": 0, "voices": 1 }] }""", "Sound data is not valid JSON")]
    [InlineData("""{ "heavyRoundDamage": 0, "hearingDistance": 2000, "sounds": [ """ + Sound + """ ] }""", "'heavyRoundDamage' must be a positive number")]
    [InlineData("""{ "heavyRoundDamage": 20, "hearingDistance": -1, "sounds": [ """ + Sound + """ ] }""", "'hearingDistance' must be a positive number")]
    [InlineData("""{ "hearingDistance": 2000, "sounds": [ """ + Sound + """ ] }""", "Sound data is not valid JSON")]
    [InlineData("""{ "heavyRoundDamage": 20, "hearingDistance": 2000, "sounds": [ """ + Sound + ", " + Sound + """ ] }""", "The id 'a' is used by more than one sound")]
    public void Bad_data_is_refused_with_a_message_naming_the_problem(string json, string expected)
    {
        var parsed = SoundCatalog.Parse(json);

        Assert.False(parsed.IsSuccess);
        Assert.Contains(expected, parsed.Error);
    }
}
