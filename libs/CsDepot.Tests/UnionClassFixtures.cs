//
// At least a portion of the code below was created using AI tool Claude Code.
//

using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using FnUtil;

namespace CsDepot.Tests;


//
// Fixtures for UnionConventions.spec.cs that are class-based C# 15 unions.
// ValidShape (a domain union) and ValidShapeDto (its DTO union) are top-level, so
// UnionConventions.FindUnions() finds them.  The unions in BadUnionClasses each
// break one convention; they are nested, so FindUnions() does not find them.
//

[Union]
public sealed class ValidShape : UnionBase
{
    public ValidShape(Circle value) : base(value) { }
    public ValidShape(Square value) : base(value) { }
}


[JsonConverter(typeof(UnionJsonConverter))]
[Union]
public sealed class ValidShapeDto : UnionBase
{
    public ValidShapeDto(CircleDto value) : base(value) { }
    public ValidShapeDto(SquareDto value) : base(value) { }
}


// Case types that each break the rule that a case is a record with no public
// setters.

public sealed class NonRecordCaseType
{
    public required int N { get; init; }
}


public sealed record class SetterCaseType
{
    public required int N { get; set; }
}


public sealed record class FieldCaseType
{
#pragma warning disable CA1051      // Visible instance fields are what this fixture is for.
    public int N;
#pragma warning restore CA1051
}


public sealed class MutableClassCaseType
{
    public int N { get; set; }
}


public static class BadUnionClasses
{
    //------------------------------------------------------------------------------
    // Nested types
    //------------------------------------------------------------------------------

    //
    // Domain unions
    //

    [JsonConverter(typeof(UnionJsonConverter))]
    [Union]
    public sealed class DomainWithConverter : UnionBase
    {
        public DomainWithConverter(Circle value) : base(value) { }
        public DomainWithConverter(Square value) : base(value) { }
    }


    [Union]
    public sealed class DomainWithDtoCase : UnionBase
    {
        public DomainWithDtoCase(Circle value) : base(value) { }
        public DomainWithDtoCase(SquareDto value) : base(value) { }
    }


    [Union]
    public sealed class NonRecordCase : UnionBase
    {
        public NonRecordCase(NonRecordCaseType value) : base(value) { }
    }


    [Union]
    public sealed class SetterCase : UnionBase
    {
        public SetterCase(SetterCaseType value) : base(value) { }
    }


    [Union]
    public sealed class FieldCase : UnionBase
    {
        public FieldCase(FieldCaseType value) : base(value) { }
    }


    [Union]
    public sealed class MutableClassCase : UnionBase
    {
        public MutableClassCase(MutableClassCaseType value) : base(value) { }
    }

    //
    // Declarations
    //

    [Union]
    public class Unsealed : UnionBase
    {
        public Unsealed(Circle value) : base(value) { }
    }


    public sealed class MissingUnionMarker : UnionBase
    {
        public MissingUnionMarker(Circle value) : base(value) { }
    }


    // Written by hand, without UnionBase, so a null payload is not rejected.
    [Union]
    public sealed class NotUnionBase : IUnion
    {
        public NotUnionBase(Circle value)
        {
            this.Value = value;
        }


        public object? Value { get; }
    }

    //
    // DTO unions
    //

    [Union]
    public sealed class NoConverterDto : UnionBase
    {
        public NoConverterDto(CircleDto value) : base(value) { }
        public NoConverterDto(SquareDto value) : base(value) { }
    }


    [JsonConverter(typeof(UnionJsonConverter))]
    [Union]
    public sealed class DomainCaseDto : UnionBase
    {
        public DomainCaseDto(Circle value) : base(value) { }
        public DomainCaseDto(SquareDto value) : base(value) { }
    }
}
