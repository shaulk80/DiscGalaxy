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
    [InlineData(WeaponKind.Cannon, null, 35, FightSounds.Autocannon)]
    [InlineData(WeaponKind.Missile, null, 20, FightSounds.Missile)]
    [InlineData(WeaponKind.Mine, null, 25, FightSounds.Mine)]
    [InlineData(WeaponKind.Cannon, 2, 4, FightSounds.HostileGun)]
    [InlineData(WeaponKind.Cannon, 2, 19.9, FightSounds.HostileGun)]
    [InlineData(WeaponKind.Cannon, 2, 20, FightSounds.HeavyGun)]
    [InlineData(WeaponKind.Cannon, 0, 25, FightSounds.HeavyGun)]
    [InlineData(WeaponKind.Shell, 0, 25, FightSounds.HeavyGun)]
    [InlineData(WeaponKind.Missile, 0, 25, FightSounds.Missile)]
    [InlineData(WeaponKind.Mine, 0, 25, FightSounds.Mine)]
    public void A_shot_whose_weapon_names_no_sound_sounds_by_its_kind_and_a_targets_round_by_its_weight(WeaponKind kind, int? shooter, double damage, string expected)
    {
        var step = StepWith([], [], new FiredShot(Here, new Vec2(1, 0), kind, shooter, damage));

        Assert.Equal(Expected(expected), FightSounds.Of(step, HeavyRoundDamage));
    }

    [Theory]
    [InlineData(WeaponKind.Cannon, null, "heavy-cannon", "heavy-cannon")]
    [InlineData(WeaponKind.Missile, null, "swarm-missile", "swarm-missile")]
    [InlineData(WeaponKind.Shell, null, "heavy-cannon", "heavy-cannon")]
    [InlineData(WeaponKind.Cannon, 2, "marksman-shot", "marksman-shot")]
    [InlineData(WeaponKind.Shell, 2, "mortar-fire", "mortar-fire")]
    [InlineData(WeaponKind.Missile, 2, "rocket-launch", "rocket-launch")]
    public void A_shot_sounds_as_its_weapon_names_in_the_data(WeaponKind kind, int? shooter, string sound, string expected)
    {
        var step = StepWith([], [], new FiredShot(Here, new Vec2(1, 0), kind, shooter, 8, 4, sound));

        Assert.Equal(Expected(expected), FightSounds.Of(step, HeavyRoundDamage));
    }

    [Theory]
    [InlineData(CueKind.BeamStart, FightSounds.Beam, false)]
    [InlineData(CueKind.BeamStop, FightSounds.Beam, true)]
    [InlineData(CueKind.AfterburnerStart, FightSounds.Afterburner, false)]
    [InlineData(CueKind.AfterburnerStop, FightSounds.Afterburner, true)]
    [InlineData(CueKind.HeatStart, FightSounds.StarHeat, false)]
    [InlineData(CueKind.HeatStop, FightSounds.StarHeat, true)]
    [InlineData(CueKind.ShieldUp, FightSounds.Shield, false)]
    [InlineData(CueKind.Dash, FightSounds.Dash, false)]
    [InlineData(CueKind.OverchargeStart, FightSounds.Overcharge, false)]
    [InlineData(CueKind.OverchargeEnd, FightSounds.OverchargeEnd, false)]
    [InlineData(CueKind.RamStart, FightSounds.Ram, false)]
    [InlineData(CueKind.ReflectStart, FightSounds.Reflect, false)]
    [InlineData(CueKind.PortalOpen, FightSounds.PortalOpen, false)]
    [InlineData(CueKind.PortalChargeStart, FightSounds.PortalCharge, false)]
    [InlineData(CueKind.PortalChargeStop, FightSounds.PortalCharge, true)]
    [InlineData(CueKind.PortalJump, FightSounds.PortalJump, false)]
    [InlineData(CueKind.MendStart, FightSounds.MendLink, false)]
    [InlineData(CueKind.WindUp, null, false)]
    [InlineData(CueKind.Burst, null, false)]
    public void A_cue_plays_or_stops_its_sound(CueKind kind, string? expected, bool stops)
    {
        var step = new FightStep(Fight, [], [], [], []) { Cues = [new FightCue(kind, Here, null)] };

        Assert.Equal(Expected(expected, stops), FightSounds.Of(step, HeavyRoundDamage));
    }

    [Theory]
    [InlineData(CueKind.BeamStart, false)]
    [InlineData(CueKind.BeamStop, true)]
    public void A_beam_cue_plays_or_stops_the_loop_it_names(CueKind kind, bool stops)
    {
        var step = new FightStep(Fight, [], [], [], []) { Cues = [new FightCue(kind, Here, null, "wide-beam")] };

        Assert.Equal(Expected("wide-beam", stops), FightSounds.Of(step, HeavyRoundDamage));
    }

    [Theory]
    [InlineData(CueKind.CloakOn, "raider-signal", "raider-signal")]
    [InlineData(CueKind.CloakOff, "raider-signal", "raider-signal")]
    [InlineData(CueKind.CloakOn, null, null)]
    [InlineData(CueKind.CloakOff, null, null)]
    [InlineData(CueKind.TeleportMark, "mend-link", "mend-link")]
    [InlineData(CueKind.TeleportIn, "strike", "strike")]
    [InlineData(CueKind.TeleportMark, null, null)]
    [InlineData(CueKind.TeleportIn, null, null)]
    [InlineData(CueKind.TeleportOut, null, null)]
    public void A_cloak_or_a_teleport_sounds_as_its_data_names_or_not_at_all(CueKind kind, string? named, string? expected)
    {
        var step = new FightStep(Fight, [], [], [], []) { Cues = [new FightCue(kind, Here, 0, named)] };

        Assert.Equal(Expected(expected), FightSounds.Of(step, HeavyRoundDamage));
    }

    /// <summary>Targets 0 to 3: a fighter with a light gun (5 damage), a gunship with a heavy one, a raider with none, a heavy mortar; 4 is past the list.</summary>
    [Theory]
    [InlineData(0, FightSounds.WindUp)]
    [InlineData(1, FightSounds.HeavyWindUp)]
    [InlineData(2, FightSounds.RaiderSignal)]
    [InlineData(3, FightSounds.HeavyWindUp)]
    [InlineData(4, null)]
    public void A_wind_up_sounds_by_the_targets_gun_or_as_a_raiders_signal(int source, string? expected)
    {
        var heavyGunship = TestEnemies.Gunship with { Gun = TestEnemies.Gunship.Gun! with { Damage = HeavyRoundDamage } };
        var fighter = TestEnemies.At(new Vec2(-500, 0), 0);
        var gunship = Enemy.Start(heavyGunship, new Vec2(500, 0));
        var raider = TestEnemies.RaiderAt(new Vec2(0, 500), 0);
        var mortar = TestEnemies.MortarAtOrigin() with { Kind = TestEnemies.Mortar with { Mortar = TestEnemies.Salvo with { Damage = HeavyRoundDamage } } };
        var fight = Fight.Start(TestShipParameters.Default, [TestWeapons.Cannon], [fighter, gunship, raider, mortar]);
        var step = new FightStep(fight, [], [], [], []) { Cues = [new FightCue(CueKind.WindUp, Here, source)] };

        Assert.Equal(Expected(expected), FightSounds.Of(step, HeavyRoundDamage));
    }

    [Theory]
    [InlineData("mortar-wind-up", "mortar-wind-up")]
    [InlineData(null, FightSounds.WindUp)]
    public void A_wind_up_sounds_as_its_weapon_names_in_the_data(string? named, string expected)
    {
        var mortar = TestEnemies.MortarAtOrigin() with { Kind = TestEnemies.Mortar with { Mortar = TestEnemies.Salvo with { Damage = 5, WindUpSound = named } } };
        var fight = Fight.Start(TestShipParameters.Default, [TestWeapons.Cannon], [mortar]);
        var step = new FightStep(fight, [], [], [], []) { Cues = [new FightCue(CueKind.WindUp, Here, 0)] };

        Assert.Equal(Expected(expected), FightSounds.Of(step, HeavyRoundDamage));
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
    [InlineData(HitTarget.Shield, 0, false, WeaponKind.Cannon, FightSounds.ShieldHit)]
    [InlineData(HitTarget.Shield, 0, false, WeaponKind.Missile, FightSounds.ShieldHit)]
    [InlineData(HitTarget.Shield, 0, false, WeaponKind.Beam, null)]
    [InlineData(HitTarget.Branch, null, false, WeaponKind.Cannon, FightSounds.BranchReflect)]
    [InlineData(HitTarget.Branch, null, false, WeaponKind.Missile, FightSounds.ShieldHit)]
    [InlineData(HitTarget.Branch, null, false, WeaponKind.Beam, null)]
    [InlineData(HitTarget.Asteroid, null, false, WeaponKind.Cannon, null)]
    [InlineData(HitTarget.Wall, null, false, WeaponKind.Missile, null)]
    public void A_hit_on_a_target_sounds_a_hit_or_its_break_up(HitTarget target, int? index, bool broke, WeaponKind weapon, string? expected)
    {
        var step = StepWith([new ShotHit(Here, target, index, broke, weapon, 5)], []);

        Assert.Equal(Expected(expected), FightSounds.Of(step, HeavyRoundDamage));
    }

    [Theory]
    [InlineData(HitTarget.Target, false, FightSounds.Hit)]
    [InlineData(HitTarget.Shield, false, FightSounds.ShieldHit)]
    [InlineData(HitTarget.Target, true, FightSounds.Kill)]
    [InlineData(HitTarget.Asteroid, false, null)]
    public void A_pulse_beams_hit_sounds_as_a_rounds(HitTarget target, bool broke, string? expected)
    {
        int? index = target == HitTarget.Asteroid ? null : 0;
        var step = StepWith([new ShotHit(Here, target, index, broke, WeaponKind.Beam, 26) { Pulse = true }], []);

        Assert.Equal(Expected(expected), FightSounds.Of(step, HeavyRoundDamage));
    }

    [Theory]
    [InlineData(false, false, new[] { FightSounds.RamHit })]
    [InlineData(false, true, new[] { FightSounds.RamHit, FightSounds.Kill })]
    [InlineData(true, false, new[] { FightSounds.ShieldHit })]
    public void A_ram_sounds_its_crunch_on_a_hull_a_shield_hit_on_a_shield_and_a_break_up(bool shielded, bool broke, string[] expected)
    {
        var step = StepWith([], []) with { Rams = [new BodyHit(Here, 0, shielded, broke, 30)] };

        Assert.Equal(expected.Select(sound => new SoundCue(sound, Here)), FightSounds.Of(step, HeavyRoundDamage));
    }

    /// <summary>The planet and the star's heat hit a target as a ram does, each with its own sound on a hull.</summary>
    [Theory]
    [InlineData(false, false, new[] { FightSounds.PlanetImpact, FightSounds.Burn })]
    [InlineData(false, true, new[] { FightSounds.PlanetImpact, FightSounds.Kill, FightSounds.Burn, FightSounds.Kill })]
    [InlineData(true, false, new[] { FightSounds.ShieldHit, FightSounds.ShieldHit })]
    public void An_impact_and_a_burn_sound_their_own_on_a_targets_hull(bool shielded, bool broke, string[] expected)
    {
        var hit = new BodyHit(Here, 0, shielded, broke, 30);
        var step = StepWith([], []) with { Crashes = [hit], Burns = [hit] };

        Assert.Equal(expected.Select(sound => new SoundCue(sound, Here)), FightSounds.Of(step, HeavyRoundDamage));
    }

    [Fact]
    public void A_reflected_round_sounds_where_it_met_the_shield()
    {
        var step = StepWith([], []) with { Reflections = [new RoundReflected(Here, 0, 20)] };

        Assert.Equal([new SoundCue(FightSounds.ReflectHit, Here)], FightSounds.Of(step, HeavyRoundDamage));
    }

    /// <summary>A hit of 10 damage: the shield's sound for the part it took, the hull's for the rest, the break-up instead of the hull's for the last points.</summary>
    [Theory]
    [InlineData(0, false, new[] { FightSounds.ShipHullHit })]
    [InlineData(0, true, new[] { FightSounds.ShipBreakup })]
    [InlineData(10, false, new[] { FightSounds.ShipShieldHit })]
    [InlineData(4, false, new[] { FightSounds.ShipShieldHit, FightSounds.ShipHullHit })]
    [InlineData(4, true, new[] { FightSounds.ShipShieldHit, FightSounds.ShipBreakup })]
    public void A_hit_on_the_ship_sounds_its_shield_its_hull_or_its_break_up(double absorbed, bool destroyed, string[] expected)
    {
        var step = StepWith([], [new ShipHit(Here, 10, absorbed, 10 - absorbed, destroyed)]);

        Assert.Equal(expected.Select(sound => new SoundCue(sound, Here)), FightSounds.Of(step, HeavyRoundDamage));
    }

    /// <summary>The arena's own hits sound theirs in place of the hull's; the shield and the break-up sound as ever.</summary>
    [Theory]
    [InlineData(ShipAttack.Heat, 0, false, new[] { FightSounds.Burn })]
    [InlineData(ShipAttack.Heat, 10, false, new[] { FightSounds.ShipShieldHit })]
    [InlineData(ShipAttack.Heat, 0, true, new[] { FightSounds.ShipBreakup })]
    [InlineData(ShipAttack.Impact, 0, false, new[] { FightSounds.PlanetImpact })]
    [InlineData(ShipAttack.Impact, 4, false, new[] { FightSounds.ShipShieldHit, FightSounds.PlanetImpact })]
    [InlineData(ShipAttack.Gun, 0, false, new[] { FightSounds.ShipHullHit })]
    public void The_heat_and_the_planet_sound_their_own_on_the_ships_hull(ShipAttack attack, double absorbed, bool destroyed, string[] expected)
    {
        var step = StepWith([], [new ShipHit(Here, 10, absorbed, 10 - absorbed, destroyed, new DamageSource(null, null, attack))]);

        Assert.Equal(expected.Select(sound => new SoundCue(sound, Here)), FightSounds.Of(step, HeavyRoundDamage));
    }

    /// <summary>A raider's discharge sounds where the raider is, then its hit on the ship where it met the hull.</summary>
    [Fact]
    public void A_strike_sounds_its_discharge_at_the_striker_and_its_hit_on_the_ship()
    {
        var raiderAt = new Vec2(70, 0);
        var fight = Fight.Start(TestShipParameters.Default, [TestWeapons.Cannon], [TestEnemies.At(new Vec2(-500, 0), 0), TestEnemies.RaiderAt(raiderAt, Math.PI)]);
        var step = new FightStep(fight, [], [], [], [new ShipHit(Here, 10, 0, 10, false)]) { Strikers = [1] };

        Assert.Equal([new SoundCue(FightSounds.Strike, raiderAt), new SoundCue(FightSounds.ShipHullHit, Here)], FightSounds.Of(step, HeavyRoundDamage));
    }
}
