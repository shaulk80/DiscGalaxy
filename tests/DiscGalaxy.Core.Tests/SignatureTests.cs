using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// The signature system and Overcharge (decision 0033). The test Overcharge costs 25 energy, runs 0.5 s, stalls the
/// recharge for 0.5 s after and cools down for 2 s from its start; while it runs the bar recharges 3 times as fast.
/// Steps are 0.25 s, so the clocks count down exactly. Key sequences are one character per step: F for F held, "."
/// for none. Phases are one character per step: R running, A its aftermath, C cooling, "-" ready.
/// </summary>
public class SignatureTests
{
    private const double Step = 0.25;

    private static readonly SignatureParameters Overcharge = new(
        SignatureKind.Overcharge, "Overcharge", Energy: 25, Seconds: 0.5, Cooldown: 2, new OverchargeParameters(RechargeFactor: 3, StallSeconds: 0.5));

    private static readonly ShipParameters Overcharged = TestShipParameters.Default with { Signature = Overcharge };

    [Theory]
    [InlineData("F", "R")]
    [InlineData(".F", "-R")]
    [InlineData("FFFFFFFFFF", "RRAACCCC--")]
    [InlineData("F.F.F.F.F", "RRAACCCCR")]
    [InlineData("F......F.F", "RRAACCCC-R")]
    public void A_press_starts_it_once_then_it_runs_its_aftermath_follows_and_it_cools_down(string keys, string expected)
    {
        var signature = Signature.Ready;
        var energy = EnergyBar.Full(100);
        var phases = new List<char>();
        foreach (var key in keys)
        {
            var step = signature.Step(key == 'F', energy, Overcharge, Step);
            signature = step.Signature;
            energy = step.Energy;
            phases.Add(PhaseName(signature.Phase));
        }

        Assert.Equal(expected, new string([.. phases]));
    }

    [Fact]
    public void A_start_takes_its_price_from_the_bar_at_once()
    {
        var step = Signature.Ready.Step(true, EnergyBar.Full(100), Overcharge, Step);

        Assert.Equal(75, step.Energy.Amount);
        Assert.Equal(new Signature(0.5, 0, 2, true), step.Signature);
    }

    [Theory]
    [InlineData(24.9, true)]
    [InlineData(100, false)]
    public void Without_the_price_in_the_bar_or_without_a_system_on_the_hull_a_press_does_nothing(double energy, bool hasSignature)
    {
        var bar = new EnergyBar(energy, 100);

        var step = Signature.Ready.Step(true, bar, hasSignature ? Overcharge : null, Step);

        Assert.Equal(SignaturePhase.Ready, step.Signature.Phase);
        Assert.Equal(bar, step.Energy);
    }

    [Theory]
    [InlineData(0.5, 0, 2, 57.5)]
    [InlineData(0, 0.5, 1.5, 50)]
    [InlineData(0, 0, 1, 52.5)]
    [InlineData(0, 0, 0, 52.5)]
    public void Overcharge_triples_the_recharge_while_it_runs_and_stops_it_in_its_aftermath(double running, double afterward, double cooldown, double expected)
    {
        var ship = Ship.Start(Overcharged) with { Energy = new EnergyBar(50, 100), Signature = new Signature(running, afterward, cooldown, false) };

        var stepped = ship.Step(ShipInput.None, Overcharged, TestArenas.Open, Step);

        Assert.Equal(expected, stepped.Energy.Amount, 9);
    }

    [Fact]
    public void A_hull_without_a_signature_system_recharges_as_usual()
    {
        var ship = Ship.Start(TestShipParameters.Default) with { Energy = new EnergyBar(50, 100), Signature = new Signature(0.5, 0.5, 2, false) };

        var stepped = ship.Step(ShipInput.None with { Signature = true }, TestShipParameters.Default, TestArenas.Open, Step);

        Assert.Equal(52.5, stepped.Energy.Amount, 9);
    }

    [Theory]
    [InlineData(0.5, true, 1)]
    [InlineData(0, true, 1.5)]
    [InlineData(0.5, false, 1.5)]
    public void Combined_fire_has_no_extra_cost_only_while_Overcharge_runs(double running, bool overcharged, double expected)
    {
        var parameters = overcharged ? Overcharged : TestShipParameters.Default;
        var ship = Ship.Start(parameters) with { Signature = new Signature(running, 0, 2, false) };

        Assert.Equal(expected, ship.CombinedFireFactor(parameters));
    }

    [Fact]
    public void Combined_fire_during_Overcharge_pays_only_the_weapons_own_energy()
    {
        var arena = TestArenas.Open with { Drones = [new DronePlacement(400, 0, 10, 20)] };
        var start = Fight.Start(Overcharged, [TestWeapons.Cannon, TestWeapons.Missile], TestArenas.Targets(arena)).ToggleSlot(1);
        var fight = start with { Ship = start.Ship with { Signature = new Signature(0.5, 0, 2, false) } };

        var fired = fight.Step(ShipInput.None, new WeaponInput(true, new Vec2(400, 0)), Overcharged, arena, 1.0 / 60).Fight;

        Assert.Single(fired.Rounds);
        Assert.Single(fired.Missiles);
        Assert.Equal(80, fired.Ship.Energy.Amount, 9);
    }

    [Fact]
    public void Pressing_F_in_a_fight_starts_Overcharge_and_cues_its_start_and_later_its_end()
    {
        var fight = Fight.Start(Overcharged, [TestWeapons.Cannon, TestWeapons.Cannon], []);
        var cues = new List<CueKind>();
        bool[] keys = [true, false, false, false];
        foreach (var held in keys)
        {
            var step = fight.Step(ShipInput.None with { Signature = held }, WeaponInput.None, Overcharged, TestArenas.Open, Step);
            fight = step.Fight;
            cues.AddRange(step.Cues.Select(cue => cue.Kind));
        }

        Assert.Equal([CueKind.OverchargeStart, CueKind.OverchargeEnd], cues);
        Assert.Equal(SignaturePhase.Afterward, fight.Ship.Signature.Phase);
    }

    private static char PhaseName(SignaturePhase phase)
    {
        return phase switch
        {
            SignaturePhase.Running => 'R',
            SignaturePhase.Afterward => 'A',
            SignaturePhase.Cooling => 'C',
            _ => '-',
        };
    }
}
