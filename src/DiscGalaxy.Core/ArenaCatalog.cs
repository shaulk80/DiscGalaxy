namespace DiscGalaxy.Core;

/// <summary>
/// Every arena a fight can be flown in, loaded from game/data/arenas, one file per arena named by its id (decision
/// 0067). The session screen offers them in this order.
/// </summary>
/// <param name="Arenas">The arenas, at least one, each with its own id; as read, in the order of their files' names.</param>
public sealed record ArenaCatalog(IReadOnlyList<ArenaLayout> Arenas)
{
    /// <summary>The arena a session starts with.</summary>
    public ArenaLayout First => Arenas[0];

    /// <param name="files">Every file of the folder, in any order.</param>
    /// <param name="debris">The kinds of debris the arenas may hold.</param>
    public static Result<ArenaCatalog> Parse(IReadOnlyList<DataFile> files, DebrisCatalog debris)
    {
        var arenas = DataFolder.Parse<ArenaLayout>(files, "Arena", arena => arena.Error(debris), arena => arena.Id);
        return arenas.Value is null
            ? Result<ArenaCatalog>.Fail(arenas.Error ?? "Arena data did not load.")
            : Result<ArenaCatalog>.Ok(new ArenaCatalog([.. arenas.Value.Select(arena => arena.WithPieces(debris))]));
    }

    /// <summary>The arena with that id, or null.</summary>
    public ArenaLayout? Find(string id)
    {
        return Arenas.FirstOrDefault(arena => arena.Id == id);
    }
}
