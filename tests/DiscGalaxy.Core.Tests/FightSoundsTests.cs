using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>Which sounds a fight step asks for, from the shots, cues, blasts, hits and break-ups it reports.</summary>
public class FightSoundsTests
{
    private const double HeavyRoundDamage = 20;

    private static readonly Fight Fight = Fight.Start(TestShipParameters.Default, [TestWeapons.Cannon], []);

    private static readonly Vec2 Here = new(30, 40);

    private static FightStep StepWith(IReadOnlyList<ShotHit> hits, IReadOnlyList<ShipHit> shipHits, params FiredShot[] fired)
    {
        return new FightStep(Fight, hits, [], [], shipHits) { Fired = fired };
    }

    private static IReadOnlyList<SoundCue> Expected(string? sound, bool stops = false)
    {
        return sound is null ? [] : [new SoundCue(sound, Here, stops)];
    }

    [Theory]
    [InlineData(WeaponKind.Cannon, null, 5, FightSounds.Autocannon)]
    [InlineData(WeaponKind.Missile, null, 20, FightSounds.Missile)]
    [InlineData(WeaponKind.Cannon, 2, 4, FightSounds.HostileGun)]
    [InlineData(WeaponKind.Cannon, 2, 19.9, FightSounds.HostileGun)]
    [InlineData(WeaponKind.Cannon, 2, 20, FightSounds.HeavyGun)]
    [InlineData(WeaponKind.Cannon, 0, 25, FightSounds.HeavyGun)]
    public void Each_shot_fired_sounds_its_gun_and_hostile_rounds_by_their_weight(WeaponKind kind, int? shooter, double damage, string expected)
    {
        var step = StepWith([], [], new FiredShot(Here, new Vec2(1, 0), kind, shooter, damage));

        Assert.Equal(Expected(expected), FightSounds.Of(step, HeavyRoundDamage));
    }

    [Theory]
    [InlineData(CueKind.BeamStart, FightSounds.Beam, false)]
    [InlineData(CueKind.BeamStop, FightSounds.Beam, true)]
    [InlineData(CueKind.AfterburnerStart, FightSounds.Afterburner, false)]
    [InlineData(CueKind.AfterburnerStop, FightSounds.Afterburner, true)]
    [InlineData(CueKind.ShieldUp, FightSounds.Shield, false)]
    [InlineData(CueKind.Dash, FightSounds.Dash, false)]
    [InlineData(CueKind.WindUp, null, false)]
    [InlineData(CueKind.Burst, null, false)]
    public void A_cue_plays_or_stops_its_sound(CueKind kind, string? expected, bool stops)
    {
        var step = new FightStep(Fight, [], [], [], []) { Cues = [new FightCue(kind, Here, null)] };

        Assert.Equal(Expected(expected, stops), FightSounds.Of(step, HeavyRoundDamage));
    }

    [Fact]
    public void A_missile_blast_sounds_where_it_exploded()
    {
        var step = new FightStep(Fight, [], [], [new Blast(Here, 70)], []);

        Assert.Equal(Expected(FightSounds.Blast), FightSounds.Of(step, HeavyRoundDamage));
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

        Assert.Equal(Expected(expected), FightSounds.Of(step, HeavyRoundDamage));
    }

    [Theory]
    [InlineData(false, FightSounds.Hit)]
    [InlineData(true, FightSounds.Kill)]
    public void A_hit_on_the_ship_sounds_a_hit_or_its_break_up(bool destroyed, string expected)
    {
        var step = StepWith([], [new ShipHit(Here, 10, 0, destroyed)]);

        Assert.Equal(Expected(expected), FightSounds.Of(step, HeavyRoundDamage));
    }
}
