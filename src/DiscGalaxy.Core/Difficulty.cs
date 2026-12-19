namespace DiscGalaxy.Core;

/// <summary>
/// How hard the enemies fight, picked on the session screen (brief, "Difficulty"; decision 0042). A level changes how an
/// enemy behaves, never how much hull it has (<see cref="EnemyLevels"/>).
/// </summary>
public enum Difficulty
{
    /// <summary>The enemies' own values in game/data/enemies.json; a session starts with it.</summary>
    Easy,

    /// <summary>The "normal" entry of an enemy's "levels".</summary>
    Normal,

    /// <summary>The "hard" entry of an enemy's "levels".</summary>
    Hard,
}
