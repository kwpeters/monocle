//
// At least a portion of the code below was created using AI tool Claude Code.
//

using System.Runtime.CompilerServices;
using FnUtil;

namespace ExampleLib.Drawing;


//
// A domain union: a closed set of cases, where each case is an existing domain
// type.  A Circle or a Rect converts to a Shape implicitly, so a case needs no
// wrapper of its own.  Read a Shape only by pattern matching on its case types;
// the compiler checks that a switch covers every case.  A Shape is a class that
// is never null, so the nullable analysis catches an empty one.
//
// Domain unions are never serialized, so they carry no JSON attributes.
// ShapeDto is its JSON shape.
//
[Union]
public sealed class Shape : UnionBase
{
    public Shape(Circle value) : base(value) { }
    public Shape(Rect value) : base(value) { }


    // Behavior that spans the cases is a switch expression on the union.  The
    // compiler checks that it is exhaustive, so there is no discard arm.
    public string Describe() => this switch {
        Circle { Radius: double r } => $"Circle, radius {r}",
        Rect { Width: double w, Height: double h } => $"{w} x {h} rectangle",
    };
}
