using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

public class MusicCatalogTests
{
    private const string Valid = """
        { "crossfadeSeconds": 2, "tracks": [
          { "id": "menu", "volumeDb": -8, "screens": ["MainMenu", "Loadout"] },
          { "id": "fight", "volumeDb": -10, "screens": ["Arena"] }
        ] }
        """;

    [Theory]
    [InlineData(Screen.MainMenu, "menu")]
    [InlineData(Screen.Loadout, "menu")]
    [InlineData(Screen.Arena, "fight")]
    [InlineData(Screen.About, null)]
    [InlineData(Screen.Exit, null)]
    public void Each_screen_gets_the_track_that_names_it_or_none(Screen screen, string? expected)
    {
        var parsed = MusicCatalog.Parse(Valid);

        Assert.True(parsed.IsSuccess, parsed.Error);
        Assert.Equal(expected, parsed.Value!.TrackFor(screen)?.Id);
        Assert.Equal(2, parsed.Value.CrossfadeSeconds);
    }

    [Fact]
    public void The_game_data_file_plays_the_fight_track_in_the_arena_and_another_on_every_other_screen_but_exit()
    {
        var catalog = GameDataFiles.Read("music.json", MusicCatalog.Parse);

        var arena = catalog.TrackFor(Screen.Arena);
        var others = Enum.GetValues<Screen>().Where(screen => screen is not Screen.Arena and not Screen.Exit).Select(catalog.TrackFor);

        Assert.NotNull(arena);
        Assert.All(others, track => Assert.True(track is not null && track != arena));
        Assert.Null(catalog.TrackFor(Screen.Exit));
    }

    [Theory]
    [InlineData("""{ "crossfadeSeconds": 2, "tracks": [] }""", "'tracks' must be a list of at least one track")]
    [InlineData("""{ "crossfadeSeconds": 2, "tracks": null }""", "'tracks' must be a list of at least one track")]
    [InlineData("""{ "crossfadeSeconds": 2, "tracks": [null] }""", "'tracks[0]' must be an object")]
    [InlineData("""{ "crossfadeSeconds": 2, "tracks": [{ "id": " ", "volumeDb": 0, "screens": ["Arena"] }] }""", "'tracks[0].id' must be a text")]
    [InlineData("""{ "crossfadeSeconds": 2, "tracks": [{ "id": "a", "volumeDb": 0, "screens": [] }] }""", "'tracks[0].screens' must be a list of at least one screen")]
    [InlineData("""{ "crossfadeSeconds": 2, "tracks": [{ "id": "a", "volumeDb": 0, "screens": ["Hangar"] }] }""", "'tracks[0].screens' names 'Hangar', which is not a screen")]
    [InlineData("""{ "crossfadeSeconds": 2, "tracks": [{ "id": "a", "volumeDb": 0, "screens": ["arena"] }] }""", "names 'arena', which is not a screen")]
    [InlineData("""{ "crossfadeSeconds": 2, "tracks": [{ "id": "a", "volumeDb": 0, "screens": ["4"] }] }""", "names '4', which is not a screen")]
    [InlineData("""{ "crossfadeSeconds": -1, "tracks": [{ "id": "a", "volumeDb": 0, "screens": ["Arena"] }] }""", "'crossfadeSeconds' must be zero or a positive number")]
    [InlineData("""{ "tracks": [{ "id": "a", "volumeDb": 0, "screens": ["Arena"] }] }""", "Music data is not valid JSON")]
    [InlineData("""{ "crossfadeSeconds": 2, "tracks": [{ "id": "a", "volumeDb": 0, "screens": ["Arena"] }, { "id": "a", "volumeDb": 0, "screens": ["About"] }] }""", "The id 'a' is used by more than one track")]
    [InlineData("""{ "crossfadeSeconds": 2, "tracks": [{ "id": "a", "volumeDb": 0, "screens": ["Arena"] }, { "id": "b", "volumeDb": 0, "screens": ["Arena"] }] }""", "The screen 'Arena' is named by more than one track")]
    public void Bad_data_is_refused_with_a_message_naming_the_problem(string json, string expected)
    {
        var parsed = MusicCatalog.Parse(json);

        Assert.False(parsed.IsSuccess);
        Assert.Contains(expected, parsed.Error);
    }
}
