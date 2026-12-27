using DiscGalaxy.Core;

namespace DiscGalaxy.Game;

/// <summary>The words of the tactical pause overlay: its title and keys, each target's mark and each weapon slot.</summary>
public static class PauseTexts
{
    public const string Title = "TACTICAL PAUSE";

    public const string ResumeKeys = "Space or Esc: resume    Mouse wheel: zoom";

    public const string SlotKeys = "1, 2: pick one slot    Alt+1, Alt+2: add or remove one";

    /// <summary>Combined fire while Overcharge runs, when it costs no more than the weapons' own energy.</summary>
    private const string NoCombinedFireCost = "Combined fire: no extra energy (Overcharge)";

    /// <summary>A target's mark: its kind and the hull it has left, such as "Turret 45/60"; how to beat it is the player's to find out (owner).</summary>
    public static string TargetName(ITarget target)
    {
        var kind = target switch
        {
            Enemy enemy => enemy.Kind.Name,
            Drone { Placement.Gun: not null } => "Turret",
            _ => "Drone",
        };
        return $"{kind} {System.Math.Ceiling(target.Hull):0}/{target.FullHull:0}";
    }

    /// <summary>The player's ship's mark in the pause: its hull left of its full hull.</summary>
    public static string ShipName(double hull, double fullHull)
    {
        return $"Your ship {System.Math.Ceiling(hull):0}/{fullHull:0}";
    }

    /// <summary>A target off the screen: its kind, hull and how far it is.</summary>
    public static string TargetFar(ITarget target, double distance)
    {
        return $"{TargetName(target)}  {distance:0} px";
    }

    public static string OutOfViewKey(bool shown)
    {
        return shown ? "T: hide the targets out of view" : "T: show the targets out of view";
    }

    /// <param name="outOfView">How many of those left are out of view, the cloaked ones left out.</param>
    /// <param name="cloaked">How many of those left are cloaked; wherever they are, the pause only counts them.</param>
    public static string TargetsLeft(int left, int all, int outOfView, int cloaked)
    {
        var hidden = cloaked > 0 ? $", {cloaked} cloaked" : string.Empty;
        return $"Targets left: {left} of {all}, {outOfView} out of view{hidden}";
    }

    /// <summary>A slot's first line: key, weapon, whether it fires, and its reload, or that all its mines are out or its shell is in flight.</summary>
    /// <param name="capped">The slot lays mines and its cap of them is out (<see cref="Gunnery.IsCapped"/>).</param>
    /// <param name="shellOut">A shell the slot fired is in flight (<see cref="ShellFlight.IsOut"/>).</param>
    public static string SlotLine(int index, WeaponSlot slot, bool active, bool capped = false, bool shellOut = false)
    {
        var fires = active ? "active" : "idle";
        var reload = slot.LockedOut ? "out of energy, release the button"
            : capped ? "all its mines are out"
            : shellOut ? "shell in flight, click to detonate"
            : slot.IsReady ? "ready" : $"reloading {slot.ReloadLeft:0.0} s";
        return $"{index + 1}  {slot.Weapon.Name}  ({fires}, {reload})";
    }

    /// <summary>A slot's second line: what the weapon does and what it costs.</summary>
    public static string SlotDetails(WeaponParameters weapon)
    {
        return weapon.Kind switch
        {
            WeaponKind.Cannon when weapon.Cannon is { } cannon =>
                $"{Times(cannon.Pellets)}{cannon.Damage:0.#} damage a round, every {cannon.Reload:0.##} s, {cannon.EnergyPerShot:0.#} energy, reach {cannon.Range:0} px",
            WeaponKind.Beam when weapon.Beam is { Pulse: { } pulse } beam =>
                $"{pulse.Damage:0.#} damage a pulse, every {pulse.Reload:0.##} s, {pulse.EnergyPerShot:0.#} energy, reach {beam.Range:0} px",
            WeaponKind.Beam when weapon.Beam is { } beam =>
                $"{beam.DamagePerSecond:0} damage a second{Strip(beam.Width)}, {beam.EnergyPerSecond:0.#} energy a second, reach {beam.Range:0} px",
            WeaponKind.Missile when weapon.Missile is { } missile =>
                $"{Times(missile.Count)}{missile.Damage:0} damage in {missile.BlastRadius:0} px, every {missile.Reload:0.##} s, {missile.EnergyPerShot:0.#} energy, {Locks(missile.Count)} near the mouse",
            WeaponKind.Mine when weapon.Mine is { } mine =>
                $"{mine.Damage:0} damage in {mine.BlastRadius:0} px, every {mine.Reload:0.##} s, {mine.EnergyPerShot:0.#} energy; arms in {mine.ArmSeconds:0.#} s, blows when a target comes within {mine.TriggerRadius:0} px or after {mine.LifeSeconds:0} s; {mine.Cap} out at most",
            WeaponKind.Shell when weapon.Shell is { } shell =>
                $"click fires, the next click detonates; {shell.Damage:0} damage in {shell.BlastRadius:0} px, every {shell.Reload:0.##} s, {shell.EnergyPerShot:0.#} energy, reach {shell.Range:0} px",
            _ => string.Empty,
        };
    }

    /// <summary>The mines a slot has out of its cap on the weapons HUD, such as "3/4"; nothing for a slot that lays no mines.</summary>
    public static string MinesOut(WeaponParameters weapon, int minesOut)
    {
        return weapon.Mine is { } mine ? $"{minesOut}/{mine.Cap}" : string.Empty;
    }

    /// <summary>"6 x " in front of a shot of several rounds or missiles; nothing for a shot of one.</summary>
    private static string Times(int count)
    {
        return count > 1 ? $"{count} x " : string.Empty;
    }

    /// <summary>" to each target in a strip 80 px wide" for a wide beam; nothing for a ray.</summary>
    private static string Strip(double width)
    {
        return width > 0 ? $" to each target in a strip {width:0} px wide" : string.Empty;
    }

    private static string Locks(int count)
    {
        return count > 1 ? "each locks its own target" : "locks";
    }

    /// <param name="factor">What combined fire multiplies the energy by now; 1 or less while Overcharge runs.</param>
    public static string CombinedFire(double factor)
    {
        if (factor <= 1)
        {
            return NoCombinedFireCost;
        }

        return $"Combined fire: every shot costs x{factor:0.##} energy";
    }

    /// <summary>The weapons HUD's line over the slots while combined fire is on, by what it multiplies the energy by now.</summary>
    public static string CombinedFireHeader(double factor)
    {
        if (factor <= 1)
        {
            return NoCombinedFireCost;
        }

        return $"Combined fire: energy x{factor:0.##}";
    }
}
