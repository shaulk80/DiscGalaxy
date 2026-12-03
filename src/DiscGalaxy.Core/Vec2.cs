namespace DiscGalaxy.Core;

/// <summary>Plain 2D vector. Core has no engine types, so the game converts to and from its own vector.</summary>
public readonly record struct Vec2(double X, double Y)
{
    public static Vec2 Zero => new(0, 0);

    public double Length => Math.Sqrt((X * X) + (Y * Y));

    public static Vec2 operator +(Vec2 left, Vec2 right)
    {
        return new Vec2(left.X + right.X, left.Y + right.Y);
    }

    public static Vec2 operator -(Vec2 left, Vec2 right)
    {
        return new Vec2(left.X - right.X, left.Y - right.Y);
    }

    public static Vec2 operator *(Vec2 vector, double scale)
    {
        return new Vec2(vector.X * scale, vector.Y * scale);
    }

    public static Vec2 FromAngle(double radians)
    {
        return new Vec2(Math.Cos(radians), Math.Sin(radians));
    }
}
