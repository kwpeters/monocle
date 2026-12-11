//
// At least a portion of the code below was created using AI tool Claude Code.
//

using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using FnUtil;

namespace ExampleLib.Drawing;


//
// The JSON shape of the Drawable domain union.  CircleDto has the same "circle"
// kind here as in ShapeDto, because the kind comes from the case type's name.
//
[JsonConverter(typeof(UnionJsonConverter))]
[Union]
public sealed class DrawableDto : UnionBase
{
    public DrawableDto(CircleDto value) : base(value) { }
    public DrawableDto(LabelDto value) : base(value) { }
}


public static class DrawableDtoExt
{
    //------------------------------------------------------------------------------
    // Static methods
    //------------------------------------------------------------------------------

    public static DrawableDto
    FromDomain(
        Drawable drawable
    ) =>
        drawable switch {
            Circle circle => CircleDtoExt.FromDomain(circle),
            Label label => LabelDtoExt.FromDomain(label),
        };


    public static Result<Drawable, string>
    ToDomain(
        this DrawableDto dto
    ) =>
        dto switch {
            CircleDto circleDto => circleDto.ToDomain().MapSuccess(Drawable (Circle circle) => circle),
            LabelDto labelDto => labelDto.ToDomain().MapSuccess(Drawable (Label label) => label),
        };
}
