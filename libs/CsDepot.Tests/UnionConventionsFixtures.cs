//
// At least a portion of the code below was created using AI tool Claude Code.
//

namespace CsDepot.Tests;


//
// The case types that the unions in UnionClassFixtures.cs wrap.
//

public sealed record class Circle
{
    public required double Radius { get; init; }
}


public sealed record class Square
{
    public required double Side { get; init; }
}


public sealed record class CircleDto
{
    public required double Radius { get; init; }
}


public sealed record class SquareDto
{
    public required double Side { get; init; }
}
