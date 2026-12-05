namespace DiscGalaxy.Core;

/// <summary>Plain 2D vector. Core has no engine types, so the game converts to and from its own vector.</summary>
public readonly record struct Vec2(double X, double Y)
{
    public static Vec2 Zero => new(0, 0);

    public double Length => Math.Sqrt((X * X) + (Y * Y));

    /// <summary>Direction in radians, from +X toward +Y (clockwise on screen), -pi to pi.</summary>
    public double Angle => Math.Atan2(Y, X);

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

    public double Dot(Vec2 other)
    {
        return (X * other.X) + (Y * other.Y);
    }

    /// <summary>The z of the 3D cross product: positive when the other vector turns counter-clockwise from this one (with y up).</summary>
    public double Cross(Vec2 other)
    {
        return (X * other.Y) - (Y * other.X);
    }

    public static Vec2 FromAngle(double radians)
    {
        return new Vec2(Math.Cos(radians), Math.Sin(radians));
    }

    /// <summary>The same vector turned by the angle, in the direction of <see cref="Angle"/> (from +X toward +Y).</summary>
    public Vec2 Rotated(double radians)
    {
        var cos = Math.Cos(radians);
        var sin = Math.Sin(radians);
        return new Vec2((X * cos) - (Y * sin), (X * sin) + (Y * cos));
    }
}
