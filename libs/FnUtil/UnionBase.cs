//
// At least a portion of the code below was created using AI tool Claude Code.
//

using System.Runtime.CompilerServices;

namespace FnUtil;


/// <summary>
/// The base class of a class-based C# 15 union.  It holds the value, which is never
/// null, and supplies the members the compiler requires of a union (<c>IUnion</c> and
/// <c>Value</c>) together with value equality, so each union declares only its cases.
/// <code>
/// [Union]
/// public sealed class Shape : UnionBase
/// {
///     public Shape(Circle value) : base(value) { }
///     public Shape(Rect value) : base(value) { }
/// }
/// </code>
/// A <c>Circle</c> converts to a <c>Shape</c> implicitly, and a <c>switch</c> over a
/// <c>Shape</c> must handle every case or the build fails.  Read a union by pattern
/// matching on its case types, not through <see cref="Value"/>.
///
/// Unlike a union struct, a union class cannot be empty: <c>default</c> and
/// <c>null</c> are null references, which the nullable analysis flags, and a
/// constructor rejects a null payload.  Two unions are equal when they are the same
/// union type and their payloads are equal, so give each case type value equality
/// (a record).
/// </summary>
public abstract class UnionBase : IUnion
{
    //------------------------------------------------------------------------------
    // Instance fields
    //------------------------------------------------------------------------------

    private readonly object _value;

    //------------------------------------------------------------------------------
    // Constructors
    //------------------------------------------------------------------------------

    protected UnionBase(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        this._value = value;
    }

    //------------------------------------------------------------------------------
    // Properties
    //------------------------------------------------------------------------------

    /// <summary>The case value that the union holds.  Never null.</summary>
    public object Value => this._value;

    object? IUnion.Value => this._value;

    //------------------------------------------------------------------------------
    // Instance methods
    //------------------------------------------------------------------------------

    public override bool
    Equals(object? obj) =>
        obj is UnionBase other && other.GetType() == this.GetType() && this._value.Equals(other._value);


    public override int
    GetHashCode() => HashCode.Combine(this.GetType(), this._value);


    public override string
    ToString() => this._value.ToString() ?? this.GetType().Name;
}
