using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

public class MusicCatalogTests
{
    private const string Valid = """
        { "crossfadeSeconds": 2, "tracks": [
          { "id": "menu", "volumeDb": -8, "screens": ["MainMenu", "Loadout"] },
          { "id": "fight", "volumeDb": -10, "screens": ["Arena"] },
          { "id": "other-fight", "volumeDb": -12, "screens": ["Arena"] }
        ] }
        """;

    [Theory]
    [InlineData(Screen.MainMenu, "menu")]
    [InlineData(Screen.Loadout, "menu")]
    [InlineData(Screen.Arena, "fight", "other-fight")]
    [InlineData(Screen.About)]
    [InlineData(Screen.Exit)]
    public void Each_screen_gets_the_tracks_that_name_it_or_none(Screen screen, params string[] expected)
    {
        var parsed = MusicCatalog.Parse(Valid);

        Assert.True(parsed.IsSuccess, parsed.Error);
        Assert.Equal(expected, parsed.Value!.TracksFor(screen).Select(track => track.Id));
        Assert.Equal(2, parsed.Value.CrossfadeSeconds);
    }

    [Fact]
    public void The_game_data_file_has_several_fight_tracks_for_the_arena_alone_and_one_other_for_every_screen_but_exit()
    {
        var catalog = GameDataFiles.Read("music.json", MusicCatalog.Parse);

        var arena = catalog.TracksFor(Screen.Arena);
        var others = Enum.GetValues<Screen>().Where(screen => screen is not Screen.Arena and not Screen.Exit).Select(catalog.TracksFor);

        Assert.True(arena.Count > 1);
        Assert.All(others, tracks => Assert.DoesNotContain(Assert.Single(tracks), arena));
        Assert.Empty(catalog.TracksFor(Screen.Exit));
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
    public void Bad_data_is_refused_with_a_message_naming_the_problem(string json, string expected)
    {
        var parsed = MusicCatalog.Parse(json);

        Assert.False(parsed.IsSuccess);
        Assert.Contains(expected, parsed.Error);
    }
}
