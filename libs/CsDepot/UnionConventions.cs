//
// At least a portion of the code below was created using AI tool Claude Code.
//

using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using FnUtil;

namespace CsDepot;


/// <summary>
/// Checks that discriminated unions follow the conventions in
/// docs/csharp_data_modeling.md.  The compiler does not check these, so every
/// assembly that defines unions runs these checks from a unit test.
/// </summary>
/// <remarks>
/// A union is a class-based C# 15 union: a sealed class with [Union] that derives
/// from <see cref="UnionBase"/>.  Its case types are existing types, found as the
/// parameter types of its public constructors.
///
/// A union whose name ends in "Dto" is a DTO union.  It is serialized, so it has
/// [JsonConverter(typeof(UnionJsonConverter))] and its case types are DTOs.  Any
/// other union is a domain union.  Domain unions are never serialized, so they
/// must not carry JSON attributes, and their case types are not DTOs.  Every case
/// type of either kind is a record with no public setters.
/// </remarks>
public static class UnionConventions
{
    //------------------------------------------------------------------------------
    // Constants
    //------------------------------------------------------------------------------

    private const BindingFlags AllInstanceMembers =
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

    private const BindingFlags PublicInstanceMembers = BindingFlags.Public | BindingFlags.Instance;

    private const string DtoSuffix = "Dto";

    //------------------------------------------------------------------------------
    // Static methods
    //------------------------------------------------------------------------------

    /// <summary>
    /// Finds the unions defined in an assembly.  Unions are found by deriving from
    /// <see cref="IUnion"/>, not by attribute, so that a union missing its [Union]
    /// attribute is still found.
    /// </summary>
    public static IReadOnlyList<Type>
    FindUnions(
        Assembly assembly
    ) =>
        assembly.GetTypes()
        .Where((type) => type.DeclaringType is null && IsUnionClass(type))
        .ToList();


    /// <summary>
    /// Checks every union in an assembly.  Returns a description of each
    /// violation found, or an empty list when all unions follow the conventions.
    /// </summary>
    public static IReadOnlyList<string>
    FindAllViolations(
        Assembly assembly
    ) =>
        FindUnions(assembly).SelectMany(FindViolations).ToList();


    /// <summary>
    /// Checks one union.  Returns a description of each violation found, or an
    /// empty list when the union follows the conventions.
    /// </summary>
    public static IReadOnlyList<string>
    FindViolations(
        Type union
    )
    {
        List<Type> cases = UnionClassCases(union);
        IEnumerable<string> jsonViolations =
            IsDto(union) ? ConverterViolations(union) : NoJsonAttributeViolations(union);

        return
        [
            .. DeclarationViolations(union),
            .. jsonViolations,
            .. cases.SelectMany((caseType) => CaseTypeViolations(union, caseType)),
            .. cases.SelectMany((caseType) => ImmutabilityViolations(union, caseType)),
        ];
    }


    // UnionBase is the base of the union classes, not a union itself.
    private static bool IsUnionClass(Type type) =>
        type.IsClass && type != typeof(UnionBase) && typeof(IUnion).IsAssignableFrom(type);


    // A union has one public constructor for each case type, and each takes
    // the case as its one parameter.
    private static List<Type>
    UnionClassCases(
        Type union
    ) =>
        [.. union.GetConstructors(PublicInstanceMembers)
            .Select((constructor) => constructor.GetParameters())
            .Where((parameters) => parameters.Length == 1)
            .Select((parameters) => parameters[0].ParameterType)];


    private static bool IsDto(Type type) => type.Name.EndsWith(DtoSuffix, StringComparison.Ordinal);


    // A domain union is never serialized, so it has no JSON attributes.  Its DTO
    // union carries them instead.
    private static IEnumerable<string>
    NoJsonAttributeViolations(
        Type union
    )
    {
        if (union.IsDefined(typeof(JsonPolymorphicAttribute)) ||
            union.IsDefined(typeof(JsonDerivedTypeAttribute)) ||
            union.IsDefined(typeof(JsonConverterAttribute)))
        {
            yield return
                $"{union.Name} is a domain union and must not have JSON attributes. " +
                $"Serialize it through a DTO union named {union.Name}{DtoSuffix}.";
        }
    }


    // A union is sealed, has [Union] (without it the compiler does not treat
    // the class as a union, so a switch is not checked), and derives from
    // UnionBase, which rejects a null payload and supplies equality.
    private static IEnumerable<string>
    DeclarationViolations(
        Type union
    )
    {
        if (!union.IsSealed)
        {
            yield return $"{union.Name} must be sealed.";
        }

        if (!union.IsDefined(typeof(UnionAttribute)))
        {
            yield return $"{union.Name} must have the [Union] attribute.";
        }

        if (!union.IsSubclassOf(typeof(UnionBase)))
        {
            yield return $"{union.Name} must derive from UnionBase.";
        }
    }


    // A DTO union is serialized by UnionJsonConverter.
    private static IEnumerable<string>
    ConverterViolations(
        Type union
    )
    {
        Option<JsonConverterAttribute> converter = union.GetCustomAttribute<JsonConverterAttribute>().ToOption();

        if (!converter.Exists((attribute) => attribute.ConverterType == typeof(UnionJsonConverter)))
        {
            yield return $"{union.Name} must have [JsonConverter(typeof(UnionJsonConverter))].";
        }
    }


    // A DTO union's cases are DTOs, and a domain union's cases are not.
    private static IEnumerable<string>
    CaseTypeViolations(
        Type union,
        Type caseType
    )
    {
        if (IsDto(union) && !IsDto(caseType))
        {
            yield return $"{union.Name} has the case {caseType.Name}, which is not a DTO. A DTO union's cases are DTOs.";
        }
        else if (!IsDto(union) && IsDto(caseType))
        {
            yield return $"{union.Name} has the case {caseType.Name}, which is a DTO. A domain union's cases are domain types.";
        }
    }


    // A case type is a record, and has no public setter other than init, and no
    // public field that can be assigned.
    private static IEnumerable<string>
    ImmutabilityViolations(
        Type union,
        Type caseType
    )
    {
        string prefix = $"{union.Name} has the case {caseType.Name}, ";

        if (!IsRecord(caseType))
        {
            yield return prefix + "which is not a record.";
        }

        foreach (PropertyInfo property in caseType.GetProperties(PublicInstanceMembers).Where(HasPublicNonInitSetter))
        {
            yield return prefix + $"whose property {property.Name} has a setter that is not init-only.";
        }

        foreach (FieldInfo field in caseType.GetFields(PublicInstanceMembers).Where((field) => !field.IsInitOnly))
        {
            yield return prefix + $"whose field {field.Name} is public and not read-only.";
        }
    }


    // The compiler gives every record a "<Clone>$" method.
    private static bool IsRecord(Type type) =>
        type.GetMethod("<Clone>$", AllInstanceMembers) is not null;


    // An init setter is one whose return parameter has the IsExternalInit modifier.
    private static bool
    HasPublicNonInitSetter(
        PropertyInfo property
    ) =>
        property.SetMethod is { IsPublic: true } setter &&
        !setter.ReturnParameter.GetRequiredCustomModifiers().Contains(typeof(IsExternalInit));
}
