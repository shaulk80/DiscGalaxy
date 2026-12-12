namespace DiscGalaxy.Core;

/// <summary>How a fight ended. Fled means the player left through the exit portal; GaveUp is a loss the player chose (Esc and a confirmation).</summary>
public enum FightOutcome
{
    Won,
    Lost,
    Fled,
    GaveUp,
}
