using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws a kill (<see cref="Explosion"/>) over its wreck, all sized by the hull's reach: a white flash that hides
/// the hull turning into pieces; a lumpy fireball of soft puffs that swell and drift apart, cooling from white-hot
/// through orange to red and on to smoke that fades; embers flung out that cool as they fly; and a smoke ring that
/// spreads and thins. It drifts on with the wreck (<see cref="WreckArt.Travel"/>). Colors above 1 bloom with the 2D
/// glow. All of it is one draw call (<see cref="TriangleBatch"/>).
/// </summary>
public static class ExplosionArt
{
    /// <summary>Seconds a kill takes to burst and clear.</summary>
    public const double Seconds = 1.1;

    /// <summary>The flash lasts this share of the burst.</summary>
    private const float FlashUntil = 0.1f;

    /// <summary>The puffs are white-hot until this share of the burst, then orange.</summary>
    private const float HotUntil = 0.12f;

    /// <summary>The puffs have cooled to red at this share of the burst and turn to smoke.</summary>
    private const float FireUntil = 0.45f;

    private const int Puffs = 7;

    private const int FewestEmbers = 8;

    private const int MostEmbers = 26;

    /// <summary>Pixels of hull reach per ember.</summary>
    private const float ReachPerEmber = 3;

    private static readonly Color Flash = new(3f, 2.8f, 2.5f);

    private static readonly Color Core = new(3f, 2.4f, 1.4f);

    private static readonly Color Fire = new(1.8f, 0.7f, 0.18f);

    private static readonly Color Halo = new(1f, 0.22f, 0.06f);

    private static readonly Color EmberHot = new(2.6f, 1.9f, 0.9f);

    private static readonly Color EmberCool = new(1.1f, 0.25f, 0.05f);

    private static readonly Color Smoke = new(0.42f, 0.36f, 0.33f);

    public static void Draw(CanvasItem canvas, Explosion explosion)
    {
        var mark = explosion.Mark;
        var progress = Mathf.Clamp(mark.Progress, 0, 1);
        var center = mark.Position + (explosion.Velocity * WreckArt.Travel((float)mark.Age));
        var batch = new TriangleBatch();
        AddSmokeRing(batch, center, mark.Size, progress);
        AddFire(batch, center, mark.Size, progress, explosion.Seed);
        if (progress < FlashUntil)
        {
            var fade = 1 - (progress / FlashUntil);
            SoftDisc.Add(batch, center, mark.Size * (1 + (0.4f * progress / FlashUntil)), Flash with { A = fade * fade });
        }

        batch.Draw(canvas);
    }

    /// <summary>
    /// The fireball turning to smoke and the embers, sized by <paramref name="size"/>, at the share of their time
    /// given, added to the batch; also the heart of a missile's blast (<see cref="BlastArt"/>).
    /// </summary>
    public static void AddFire(TriangleBatch batch, Vector2 center, float size, float progress, ulong seed)
    {
        AddFireball(batch, center, size, progress, seed);
        AddEmbers(batch, center, size, progress, seed);
    }

    /// <summary>A soft ring of smoke that spreads from the hull's edge to a little over twice its reach.</summary>
    private static void AddSmokeRing(TriangleBatch batch, Vector2 center, float size, float progress)
    {
        var spread = 1 - ((1 - progress) * (1 - progress));
        var radius = size * (0.8f + (1.4f * spread));
        var half = size * 0.45f * (1 - (0.4f * progress));
        var strength = 0.5f * Mathf.Pow(1 - progress, 1.5f);
        var clear = Smoke with { A = 0 };
        RingBand.Add(batch, RingArc.Full(center, Mathf.Max(radius - half, 0), radius), clear, Smoke with { A = strength });
        RingBand.Add(batch, RingArc.Full(center, radius, radius + half), Smoke with { A = strength }, clear);
    }

    /// <summary>
    /// A red glow under soft puffs on places fixed by the seed, each a little ahead of or behind the others in
    /// cooling, and a white-hot heart while the fire burns.
    /// </summary>
    private static void AddFireball(TriangleBatch batch, Vector2 center, float size, float progress, ulong seed)
    {
        var burn = Mathf.Min(progress / FireUntil, 1);
        var swell = Mathf.Sqrt(progress);
        var flicker = 0.9f + (0.2f * GlowStroke.Flicker(seed));
        SoftDisc.Add(batch, center, size * (1.3f + (0.5f * swell)) * flicker, Halo with { A = 0.35f * (1 - burn) });
        for (var puff = 0; puff < Puffs; puff++)
        {
            var own = Mathf.Clamp(progress * (0.85f + (0.3f * SeedNoise.Unit(seed, 100 + (puff * 3)))), 0, 1);
            var direction = Vector2.Right.Rotated(Mathf.Tau * ((puff + SeedNoise.Unit(seed, 101 + (puff * 3))) / Puffs));
            var distance = size * (0.15f + (0.3f * SeedNoise.Unit(seed, 102 + (puff * 3)))) * (0.6f + (0.8f * swell));
            var radius = size * (0.35f + (0.2f * SeedNoise.Unit(seed, 103 + (puff * 3)))) * (0.8f + (0.8f * swell));
            SoftDisc.Add(batch, center + (direction * distance), radius, Heat(own));
        }

        if (burn < 1)
        {
            SoftDisc.Add(batch, center, size * 0.45f * (1 - burn) * flicker, Core);
        }
    }

    /// <summary>A puff's color at its share of the burst: white-hot, orange, red, then smoke that fades.</summary>
    private static Color Heat(float progress)
    {
        if (progress < HotUntil)
        {
            return Core.Lerp(Fire, progress / HotUntil);
        }

        if (progress < FireUntil)
        {
            return Fire.Lerp(Halo, (progress - HotUntil) / (FireUntil - HotUntil));
        }

        var cooled = (progress - FireUntil) / (1 - FireUntil);
        return Halo.Lerp(Smoke, Mathf.Min(cooled * 3, 1)) with { A = 0.7f * (1 - cooled) };
    }

    /// <summary>Embers flung out on paths fixed by the seed, slowing, cooling and burning out one by one.</summary>
    private static void AddEmbers(TriangleBatch batch, Vector2 center, float size, float progress, ulong seed)
    {
        var count = Mathf.Clamp(Mathf.RoundToInt(size / ReachPerEmber), FewestEmbers, MostEmbers);
        for (var ember = 0; ember < count; ember++)
        {
            var life = 0.45f + (0.55f * SeedNoise.Unit(seed, (ember * 4) + 1));
            var age = progress / life;
            if (age >= 1)
            {
                continue;
            }

            var direction = Vector2.Right.Rotated(Mathf.Tau * SeedNoise.Unit(seed, ember * 4));
            var reach = size * (1.2f + (1.8f * SeedNoise.Unit(seed, (ember * 4) + 2)));
            var flown = 1 - ((1 - age) * (1 - age));
            var tip = center + (direction * reach * flown);
            var tail = tip - (direction * size * 0.5f * (1 - age));
            var color = EmberHot.Lerp(EmberCool, age);
            GlowStroke.Add(batch, tail, tip, 0, 2.2f * (1 - (0.5f * age)), color with { A = 0 }, color with { A = 1 - (age * age) });
        }
    }
}
