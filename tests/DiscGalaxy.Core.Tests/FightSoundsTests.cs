using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>Which sounds a fight step asks for, from the shots, hits and break-ups it reports.</summary>
public class FightSoundsTests
{
    private static readonly Fight Fight = Fight.Start(TestShipParameters.Default, [TestWeapons.Cannon], []);

    private static readonly Vec2 Here = new(30, 40);

    private static FightStep StepWith(IReadOnlyList<ShotHit> hits, IReadOnlyList<ShipHit> shipHits, params FiredShot[] fired)
    {
        return new FightStep(Fight, hits, [], [], shipHits) { Fired = fired };
    }

    [Theory]
    [InlineData(WeaponKind.Cannon, null, FightSounds.Autocannon)]
    [InlineData(WeaponKind.Cannon, 2, null)]
    [InlineData(WeaponKind.Missile, null, null)]
    public void Only_the_ships_own_rounds_sound_the_autocannon(WeaponKind kind, int? shooter, string? expected)
    {
        var step = StepWith([], [], new FiredShot(Here, new Vec2(1, 0), kind, shooter, 5));

        var sounds = FightSounds.Of(step);

        IReadOnlyList<SoundCue> wanted = expected is null ? [] : [new SoundCue(expected, Here)];
        Assert.Equal(wanted, sounds);
    }

    [Theory]
    [InlineData(HitTarget.Target, 0, false, WeaponKind.Cannon, FightSounds.Hit)]
    [InlineData(HitTarget.Target, 0, false, WeaponKind.Missile, FightSounds.Hit)]
    [InlineData(HitTarget.Target, 0, false, WeaponKind.Beam, null)]
    [InlineData(HitTarget.Target, 0, true, WeaponKind.Beam, FightSounds.Kill)]
    [InlineData(HitTarget.Target, 0, true, WeaponKind.Cannon, FightSounds.Kill)]
    [InlineData(HitTarget.Asteroid, null, false, WeaponKind.Cannon, null)]
    public void A_hit_on_a_target_sounds_a_hit_or_its_break_up(HitTarget target, int? index, bool broke, WeaponKind weapon, string? expected)
    {
        var step = StepWith([new ShotHit(Here, target, index, broke, weapon, 5)], []);

        var sounds = FightSounds.Of(step);

        IReadOnlyList<SoundCue> wanted = expected is null ? [] : [new SoundCue(expected, Here)];
        Assert.Equal(wanted, sounds);
    }

    [Theory]
    [InlineData(false, FightSounds.Hit)]
    [InlineData(true, FightSounds.Kill)]
    public void A_hit_on_the_ship_sounds_a_hit_or_its_break_up(bool destroyed, string expected)
    {
        var step = StepWith([], [new ShipHit(Here, 10, 0, destroyed)]);

        Assert.Equal([new SoundCue(expected, Here)], FightSounds.Of(step));
    }
}
