using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>The game's pirate rocket boat against the game's hulls, with the values of game/data (decision 0047).</summary>
public class RocketBoatTests
{
    private const double Step = 1.0 / 60;

    /// <summary>The missiles are launched from about the distance the boat circles at.</summary>
    private static readonly Vec2 From = new(600, 0);

    public static TheoryData<string, Difficulty> HullsAndLevels()
    {
        var data = new TheoryData<string, Difficulty>();
        foreach (var hull in GameDataFiles.Hulls().Hulls)
        {
            foreach (var difficulty in Enum.GetValues<Difficulty>())
            {
                data.Add(hull.Id, difficulty);
            }
        }

        return data;
    }

    private static ShipParameters Hull(string id)
    {
        return GameDataFiles.Hulls().Hulls.Single(hull => hull.Id == id);
    }

    private static EnemyKind BoatAt(Difficulty difficulty)
    {
        return GameDataFiles.Enemies().At(difficulty).Value!.Find("pirate-rocket-boat")!;
    }

    /// <summary>A pair in flight at a ship at the origin, and no boat to launch more; a drone far off keeps the fight going.</summary>
    private static Fight Pair(ShipParameters ship, LauncherParameters launcher)
    {
        var source = new DamageSource(RosterShip.Enemy, null, ShipAttack.Missile);
        var missiles = Enumerable.Range(0, launcher.Shots).Select(shot => HostileMissile.Launched(From, launcher.Direction(shot, new Vec2(-1, 0)), launcher, source)).ToList();
        return Fight.Start(ship, [], [Drone.Start(new DronePlacement(0, 90_000, 10, 50))]) with { HostileMissiles = missiles };
    }

    private static Fight AfterPair(Fight fight, ShipParameters ship, ArenaLayout arena, Func<Fight, ShipInput> input)
    {
        while (fight.HostileMissiles.Count > 0 && fight.Outcome is null)
        {
            fight = fight.Step(input(fight), WeaponInput.None, ship, arena, Step).Fight;
        }

        return fight;
    }

    /// <summary>Staying still is no answer: the whole pair hits, at every level, with every hull.</summary>
    [Theory]
    [MemberData(nameof(HullsAndLevels))]
    public void A_pair_hits_a_still_ship(string hullId, Difficulty difficulty)
    {
        var ship = Hull(hullId);
        var launcher = BoatAt(difficulty).Launcher!;

        var after = AfterPair(Pair(ship, launcher), ship, TestArenas.Open, _ => ShipInput.None);

        Assert.Equal(2, launcher.Shots);
        Assert.Equal(launcher.Shots * launcher.Damage, ship.HullPoints - after.Ship.Hull, 6);
    }

    /// <summary>
    /// The owner's hand test (M10 task 2): the balanced hull, flying straight away at its full speed from a pair
    /// launched at the boat's distance, is caught without the afterburner and gets away with it, at every level.
    /// </summary>
    [Theory]
    [InlineData(Difficulty.Easy)]
    [InlineData(Difficulty.Normal)]
    [InlineData(Difficulty.Hard)]
    public void Only_the_afterburner_outruns_a_pair(Difficulty difficulty)
    {
        var ship = Hull("balanced");
        var pair = Pair(ship, BoatAt(difficulty).Launcher!);
        var away = new ShipState(Vec2.Zero, new Vec2(-ship.MaxSpeed, 0), Math.PI);
        var fleeing = pair with { Ship = pair.Ship with { Motion = away } };

        Assert.True(AfterPair(fleeing, ship, TestArenas.Open, _ => ShipInput.None with { Thrust = 1 }).Ship.Hull < ship.HullPoints, "It got away without the afterburner.");
        Assert.Equal(ship.HullPoints, AfterPair(fleeing, ship, TestArenas.Open, _ => ShipInput.None with { Thrust = 1, Afterburner = true }).Ship.Hull);
    }

    /// <summary>The owner's hand test: a missile Reflect sends back must reach its boat, also while the boat flies away or across.</summary>
    [Theory]
    [InlineData(Difficulty.Easy, 0)]
    [InlineData(Difficulty.Normal, 0)]
    [InlineData(Difficulty.Hard, 0)]
    [InlineData(Difficulty.Easy, Math.PI / 2)]
    [InlineData(Difficulty.Normal, Math.PI / 2)]
    [InlineData(Difficulty.Hard, Math.PI / 2)]
    public void A_reflected_missile_reaches_its_boat(Difficulty difficulty, double heading)
    {
        var ship = Hull("fast");
        var kind = BoatAt(difficulty);
        var velocity = Vec2.FromAngle(heading) * kind.Flight.MaxSpeed;
        var boat = new Enemy(kind, new ShipState(From, velocity, heading), kind.HullPoints, new GunState(0, 60));
        var missile = HostileMissile.Launched(new Vec2(ship.Shield.Radius + 5, 0), new Vec2(-1, 0), kind.Launcher!, boat.Source(ShipAttack.Missile)) with { Shooter = 0 };
        var fight = Fight.Start(ship, [], [boat]) with { HostileMissiles = [missile] };

        do
        {
            fight = fight.Step(ShipInput.None with { Signature = true }, WeaponInput.None, ship, TestArenas.Open, Step).Fight;
        }
        while (fight.HostileMissiles.Count + fight.Missiles.Count > 0);

        Assert.Equal(ship.HullPoints, fight.Ship.Hull);
        Assert.True(fight.Targets[0].Hull < kind.HullPoints, "It never reached the boat.");
    }

    /// <summary>
    /// The owner's rule (2026-12-21): the shield alone can cover a still ship on Easy, but not on Normal and Hard, where the
    /// salvos follow each other sooner than it cools down. Its pilot times it well: up just before a pair, down once it is over.
    /// </summary>
    [Theory]
    [MemberData(nameof(HullsAndLevels))]
    public void A_well_timed_shield_covers_a_still_ship_on_easy_only(string hullId, Difficulty difficulty)
    {
        const double Seconds = 45;
        const double RaiseSeconds = 0.05;
        const double KeepSeconds = 0.45;
        var ship = Hull(hullId) with { HullPoints = 10_000 };
        var kind = BoatAt(difficulty);
        var fight = Fight.Start(ship, [], [Enemy.Start(kind, new Vec2(-1000, -1100))]);
        for (var seconds = 0.0; seconds < Seconds; seconds += Step)
        {
            var reach = ship.Shield.Radius + (kind.Launcher!.Speed * (fight.Ship.Shield.On ? KeepSeconds : RaiseSeconds));
            var threatened = fight.HostileMissiles.Any(missile => (missile.Position - fight.Ship.Motion.Position).Length < reach);
            fight = fight.Step(ShipInput.None with { Shield = threatened }, WeaponInput.None, ship, GameDataFiles.Arena(), Step).Fight;
        }

        var taken = Assert.Single(fight.Damage.Entries);
        var share = taken.Hull / (taken.Hull + taken.Shield);
        var expected = difficulty switch
        {
            Difficulty.Easy => new { Least = 0.0, Most = 0.05 },
            Difficulty.Normal => new { Least = 0.1, Most = 0.4 },
            _ => new { Least = 0.3, Most = 0.6 },
        };
        Assert.InRange(share, expected.Least, expected.Most);
    }

    /// <summary>Two of them (the owner's boss idea) take turns, so the first missiles of their salvos are never less than their turn and a wind-up apart.</summary>
    [Theory]
    [InlineData(Difficulty.Easy)]
    [InlineData(Difficulty.Normal)]
    [InlineData(Difficulty.Hard)]
    public void Two_boats_launch_in_turns(Difficulty difficulty)
    {
        const double Seconds = 30;
        var ship = Hull("balanced") with { HullPoints = 10_000 };
        var kind = BoatAt(difficulty);
        var fight = Fight.Start(ship, [], [Enemy.Start(kind, new Vec2(-1000, -1100)), Enemy.Start(kind, new Vec2(1000, 1100))]);
        var salvos = new List<FightCue>();
        var times = new List<double>();
        for (var seconds = 0.0; seconds < Seconds; seconds += Step)
        {
            var step = fight.Step(ShipInput.None, WeaponInput.None, ship, GameDataFiles.Arena(), Step);
            fight = step.Fight;
            foreach (var salvo in step.Cues.Where(cue => cue.Kind == CueKind.Burst))
            {
                salvos.Add(salvo);
                times.Add(seconds);
            }
        }

        var least = kind.Phases[0].Skirmish!.TurnSeconds + kind.Launcher!.WindUp;
        Assert.Equal([0, 1], salvos.Select(salvo => salvo.Source!.Value).Distinct().Order());
        Assert.All(times.Zip(times.Skip(1), (first, next) => next - first), gap => Assert.True(gap >= least, $"Only {gap:0.00} s between two salvos."));
    }

    /// <summary>Another: an asteroid between them stops both.</summary>
    [Theory]
    [MemberData(nameof(HullsAndLevels))]
    public void An_asteroid_between_stops_a_pair(string hullId, Difficulty difficulty)
    {
        var ship = Hull(hullId);
        var arena = TestArenas.Open with { Asteroids = [new Asteroid(200, 0, 90)] };

        var after = AfterPair(Pair(ship, BoatAt(difficulty).Launcher!), ship, arena, _ => ShipInput.None);

        Assert.Equal(ship.HullPoints, after.Ship.Hull);
    }

    /// <summary>One autocannon round shoots one down, as does any other of the guns' but the rapid autocannon's.</summary>
    [Theory]
    [InlineData("autocannon", 1)]
    [InlineData("scatter-gun", 1)]
    [InlineData("rapid-cannon", 2)]
    public void A_round_or_two_shoots_a_missile_down(string weaponId, int rounds)
    {
        var damage = GameDataFiles.Weapons().Weapons.Single(weapon => weapon.Id == weaponId).Cannon!.Damage;

        Assert.All(Enum.GetValues<Difficulty>(), difficulty => Assert.Equal(rounds, Math.Ceiling(BoatAt(difficulty).Launcher!.MissileHull / damage)));
    }

    /// <summary>The whole boat in the game's arena: it launches at a still ship again and again, and every kind of hit is its missiles'.</summary>
    [Theory]
    [InlineData(Difficulty.Easy)]
    [InlineData(Difficulty.Normal)]
    [InlineData(Difficulty.Hard)]
    public void It_goes_on_launching_at_a_still_ship(Difficulty difficulty)
    {
        const double Seconds = 30;
        var ship = Hull("balanced") with { HullPoints = 10_000 };
        var fight = Fight.Start(ship, [], [Enemy.Start(BoatAt(difficulty), new Vec2(-1000, -1100))]);
        var launched = 0;
        for (var seconds = 0.0; seconds < Seconds; seconds += Step)
        {
            var step = fight.Step(ShipInput.None, WeaponInput.None, ship, GameDataFiles.Arena(), Step);
            fight = step.Fight;
            launched += step.Fired.Count(shot => shot.IsHostile);
        }

        Assert.True(launched >= 10, $"Only {launched} missiles in {Seconds} s.");
        Assert.Equal(ShipAttack.Missile, Assert.Single(fight.Damage.Entries).Source.Attack);
    }
}
