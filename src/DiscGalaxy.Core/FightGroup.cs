namespace DiscGalaxy.Core;

/// <summary>The groups the session screen lists the fights in, in this order (<see cref="FightPlan.Group"/>).</summary>
public enum FightGroup
{
    /// <summary>A fight with the practice drones and turrets of arena.json.</summary>
    Training,

    /// <summary>Enemies of one kind.</summary>
    SingleEnemy,

    /// <summary>Enemies of more than one kind.</summary>
    Mixed,

    /// <summary>Enemies with random starts: drawn for a budget (<see cref="RandomFight"/>) or picked by the player (<see cref="CustomFight"/>).</summary>
    Random,
}
