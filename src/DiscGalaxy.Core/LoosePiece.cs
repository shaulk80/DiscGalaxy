namespace DiscGalaxy.Core;

/// <summary>
/// A loose piece of debris during a fight (<see cref="Fight.Loose"/>, decision 0069): where it is now and how it moves. For
/// the rules a light one is one circle, however it is turned; a heavy one has the circles of its kind (<see cref="CircleAt"/>).
/// </summary>
/// <param name="Radius">Pixels, of the circle around it (<see cref="DebrisPiece.Around"/>).</param>
/// <param name="Heading">Radians it is turned, clockwise on the screen.</param>
/// <param name="Scale">Its size as a share of its kind's.</param>
/// <param name="Turn">The way it turns while it moves: 1 clockwise, -1 the other way. A long one turns by <paramref name="TurnSpeed"/> instead.</param>
/// <param name="IsHeavy">True for the larger pieces that hardly give way (<see cref="LooseRules.Heavy"/>).</param>
/// <param name="TurnSpeed">Radians per second a long piece (<see cref="IsLong"/>) turns, clockwise, from where it was pushed (<see cref="Shoved"/>).</param>
public readonly record struct LoosePiece(DebrisKind Kind, Vec2 Position, double Radius, double Heading, double Scale, int Turn, Vec2 Velocity = default, bool IsHeavy = false, double TurnSpeed = 0)
{
    /// <summary>Slower than this, in pixels per second, a piece comes to rest.</summary>
    private const double RestSpeed = 3;

    /// <summary>The same for a heavy piece: a ship's steady thrust adds less than <see cref="RestSpeed"/> to it in a step, and must still move it.</summary>
    private const double HeavyRestSpeed = 0.1;

    /// <summary>A long piece resists turning like a rod: by this share of its mass times its radius squared.</summary>
    private const double RodInertia = 1.0 / 3;

    /// <summary>One circle around all of it.</summary>
    public Circle Shape => new(Position, Radius);

    /// <summary>How many circles it is bumped and shot by.</summary>
    public int CircleCount => IsHeavy ? Kind.Circles.Count : 1;

    /// <summary>True for a heavy piece of several circles, which a push beside its middle turns.</summary>
    public bool IsLong => CircleCount > 1;

    public bool IsMoving => Velocity != Vec2.Zero || TurnSpeed != 0;

    /// <summary>One of the circles it is bumped and shot by, as it lies now.</summary>
    public Circle CircleAt(int index)
    {
        return IsHeavy ? Kind.Circles[index].Placed(Position, Heading, Scale) : Shape;
    }

    /// <summary>The piece at rest where the arena puts it.</summary>
    /// <param name="index">Its place among the loose pieces; every other one turns the other way.</param>
    public static LoosePiece Start(DebrisPiece piece, int index, LooseRules rules)
    {
        var radius = piece.Around.Radius;
        return new LoosePiece(piece.Kind, piece.Position, radius, piece.Heading, piece.Scale, index % 2 == 0 ? 1 : -1, IsHeavy: rules.IsHeavy(radius));
    }

    /// <summary>One step of its own motion: it flies straight on, turns, and both slow down until it lies still.</summary>
    public LoosePiece Flown(LooseRules rules, double deltaSeconds)
    {
        var speed = Velocity.Length;
        var restSpeed = IsHeavy ? HeavyRestSpeed : RestSpeed;
        if (speed < restSpeed && Math.Abs(TurnSpeed) * Radius < restSpeed)
        {
            return this with { Velocity = Vec2.Zero, TurnSpeed = 0 };
        }

        var turning = IsLong ? TurnSpeed : Turn * rules.Spin * rules.TurnShareOf(Radius) * (speed / rules.MaxSpeed);
        var kept = Math.Exp(-rules.Drag * deltaSeconds);
        return this with
        {
            Position = Position + (Velocity * deltaSeconds),
            Heading = Heading + (turning * deltaSeconds),
            Velocity = Velocity * kept,
            TurnSpeed = TurnSpeed * kept,
        };
    }

    /// <summary>Moved by the shift, with the velocity change added, up to the rules' top speed.</summary>
    public LoosePiece Knocked(Vec2 shift, Vec2 velocityChange, LooseRules rules)
    {
        var velocity = Velocity + velocityChange;
        var speed = velocity.Length;
        return this with
        {
            Position = Position + shift,
            Velocity = speed > rules.MaxSpeed ? velocity * (rules.MaxSpeed / speed) : velocity,
        };
    }

    /// <summary>How fast the circle's middle moves that way: with the piece, and round its middle as it turns.</summary>
    /// <param name="way">Unit vector.</param>
    public double SpeedAt(Circle circle, Vec2 way)
    {
        return Velocity.Dot(way) + (TurnSpeed * LeverOf(circle, way));
    }

    /// <summary>The mass a push that way on the circle meets: all of it through the middle, less toward the end of a long piece, which turns out of the way.</summary>
    /// <param name="way">Unit vector.</param>
    public double MassAt(Circle circle, Vec2 way, LooseRules rules)
    {
        var lever = LeverOf(circle, way) / Radius;
        return rules.MassOf(Radius) / (1 + (lever * lever / RodInertia));
    }

    /// <summary>After a push on one of its circles: faster that way, and a long piece turning by it, the more the nearer to its end.</summary>
    /// <param name="way">Unit vector.</param>
    /// <param name="impulse">Mass, as a share of the balanced hull's, times pixels per second.</param>
    public LoosePiece Shoved(Circle circle, Vec2 way, double impulse, LooseRules rules)
    {
        var mass = rules.MassOf(Radius);
        var turnSpeed = TurnSpeed + (impulse * LeverOf(circle, way) / (mass * RodInertia * Radius * Radius));
        return Knocked(Vec2.Zero, way * (impulse / mass), rules) with { TurnSpeed = Math.Clamp(turnSpeed, -rules.Spin, rules.Spin) };
    }

    /// <summary>Pixels between its middle and the line of a push that way on the circle, positive when the push turns it clockwise; none for a compact piece.</summary>
    private double LeverOf(Circle circle, Vec2 way)
    {
        if (!IsLong)
        {
            return 0;
        }

        var arm = circle.Center - Position;
        return (arm.X * way.Y) - (arm.Y * way.X);
    }

    /// <summary>Pushed straight away from the point, at the speed the push gives the largest light piece; a lighter one gets more, a heavy one less.</summary>
    public LoosePiece PushedFrom(Vec2 point, double push, LooseRules rules)
    {
        var offset = Position - point;
        var away = offset.Length > 0 ? offset * (1 / offset.Length) : Vec2.FromAngle(Heading);
        return Knocked(Vec2.Zero, away * (push * rules.Mass / rules.MassOf(Radius)), rules);
    }
}
