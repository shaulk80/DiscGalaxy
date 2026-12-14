using System.Collections.Generic;

namespace DiscGalaxy.Game.Checks;

/// <summary>One hull's row in the wreck sheet (<see cref="WreckSheet"/>).</summary>
/// <param name="SpriteId">The sprite its pieces are cut from.</param>
/// <param name="Reach">Pixels from the hull's center to its farthest corner.</param>
/// <param name="Shards">Its pieces.</param>
/// <param name="Ship">True for a hull the player flies.</param>
public sealed record SheetRow(string SpriteId, float Reach, IReadOnlyList<Shard> Shards, bool Ship);
