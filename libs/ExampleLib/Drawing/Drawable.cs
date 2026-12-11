//
// At least a portion of the code below was created using AI tool Claude Code.
//

using System.Runtime.CompilerServices;
using FnUtil;

namespace ExampleLib.Drawing;


//
// A second domain union that also contains Circle.  Neither union knows about
// the other, and Circle is a case of both without a wrapper in either.
//
[Union]
public sealed class Drawable : UnionBase
{
    public Drawable(Circle value) : base(value) { }
    public Drawable(Label value) : base(value) { }
}
