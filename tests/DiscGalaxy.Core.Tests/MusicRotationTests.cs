using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

public class MusicRotationTests
{
    private const int Fights = 100;

    private static readonly MusicTrack Menu = new("menu", -8, [nameof(Screen.MainMenu), nameof(Screen.Loadout), nameof(Screen.Result)]);

    private static readonly MusicTrack[] FightTracks = [Fight("a"), Fight("b"), Fight("c")];

    [Fact]
    public void Each_fight_gets_another_track_than_the_one_before_and_all_get_their_turn()
    {
        var rotation = Rotation(FightTracks);
        var played = new List<MusicTrack?>();
        for (var fight = 0; fight < Fights; fight++)
        {
            played.Add(rotation.MoveTo(Screen.Arena));
            Assert.Equal(Menu, rotation.MoveTo(Screen.Result));
        }

        Assert.DoesNotContain(played.Zip(played.Skip(1)), pair => pair.First == pair.Second);
        Assert.Equal(FightTracks.Length, played.Distinct().Count());
    }

    [Theory]
    [InlineData(Screen.MainMenu, Screen.Loadout)]
    [InlineData(Screen.Arena, Screen.Arena)]
    public void A_track_plays_on_across_the_screens_it_belongs_to(Screen first, Screen second)
    {
        var rotation = Rotation(FightTracks);
        var playing = rotation.MoveTo(first);

        Assert.NotNull(playing);
        Assert.Equal(playing, rotation.MoveTo(second));
        Assert.Equal(playing, rotation.Current);
    }

    [Fact]
    public void A_single_fight_track_plays_in_every_fight()
    {
        var rotation = Rotation(FightTracks[0]);
        var first = rotation.MoveTo(Screen.Arena);
        rotation.MoveTo(Screen.Result);

        Assert.Equal(FightTracks[0], first);
        Assert.Equal(first, rotation.MoveTo(Screen.Arena));
    }

    [Fact]
    public void A_screen_without_music_and_a_stop_are_silent()
    {
        var rotation = Rotation(FightTracks);
        rotation.MoveTo(Screen.MainMenu);

        Assert.Null(rotation.MoveTo(Screen.Exit));

        rotation.MoveTo(Screen.MainMenu);
        rotation.Stop();

        Assert.Null(rotation.Current);
    }

    private static MusicRotation Rotation(params MusicTrack[] fightTracks)
    {
        return new MusicRotation(new MusicCatalog([Menu, .. fightTracks], 2), new Random(1));
    }

    private static MusicTrack Fight(string id)
    {
        return new MusicTrack(id, -10, [nameof(Screen.Arena)]);
    }
}
