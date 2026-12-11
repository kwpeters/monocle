//
// At least a portion of the code below was created using AI tool Claude Code.
//

using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using FnUtil;

namespace ExampleLib.Drawing;


//
// A DTO union: the JSON shape of the Shape domain union.  It mirrors Shape case
// for case, and each case is the DTO of the domain type that the matching Shape
// case holds.  UnionJsonConverter writes the "kind" of each case, which is the
// lowerCamelCase name of its type without the Dto suffix ("circle", not
// "circleDto").
//
[JsonConverter(typeof(UnionJsonConverter))]
[Union]
public sealed class ShapeDto : UnionBase
{
    public ShapeDto(CircleDto value) : base(value) { }
    public ShapeDto(RectDto value) : base(value) { }
}


//
// Mapping between the DTO union and the domain union.  The compiler checks that
// both switches cover every case.
//
public static class ShapeDtoExt
{
    //------------------------------------------------------------------------------
    // Static methods
    //------------------------------------------------------------------------------

    public static ShapeDto
    FromDomain(
        Shape shape
    ) => shape switch {
        Circle circle => CircleDtoExt.FromDomain(circle),
        Rect rect => RectDtoExt.FromDomain(rect),
    };


    public static Result<Shape, string>
    ToDomain(
        this ShapeDto dto
    ) =>
        dto switch {
            CircleDto circleDto => circleDto.ToDomain().MapSuccess(Shape (Circle circle) => circle),
            RectDto rectDto => rectDto.ToDomain().MapSuccess(Shape (Rect rect) => rect),
        };
}
