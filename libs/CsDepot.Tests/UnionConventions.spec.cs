//
// At least a portion of the code below was created using AI tool Claude Code.
//

namespace CsDepot.Tests;


public class UnionConventionsTests
{
    //
    // ══════════════════════════════════════════════════════════════════════
    // ── FindUnions ───────────────────────────────────────────────────────
    // ══════════════════════════════════════════════════════════════════════
    //

    [Fact]
    public void FindUnions_WhenAssemblyHasTopLevelUnions_ReturnsDomainAndDtoUnions()
    {
        IReadOnlyList<Type> unions = UnionConventions.FindUnions(typeof(ValidShape).Assembly);

        Assert.Equal(
            [typeof(ValidShape), typeof(ValidShapeDto)],
            unions.OrderBy((union) => union.Name));
    }

    //
    // ══════════════════════════════════════════════════════════════════════
    // ── FindAllViolations ────────────────────────────────────────────────
    // ══════════════════════════════════════════════════════════════════════
    //

    [Fact]
    public void FindAllViolations_WhenAllUnionsFollowConventions_ReturnsEmpty()
    {
        IReadOnlyList<string> violations = UnionConventions.FindAllViolations(typeof(ValidShape).Assembly);

        Assert.Empty(violations);
    }

    //
    // ══════════════════════════════════════════════════════════════════════
    // ── FindViolations ───────────────────────────────────────────────────
    // ══════════════════════════════════════════════════════════════════════
    //

    [Theory]
    [InlineData(typeof(ValidShape))]
    [InlineData(typeof(ValidShapeDto))]
    public void FindViolations_WhenUnionFollowsConventions_ReturnsEmpty(Type union)
    {
        IReadOnlyList<string> violations = UnionConventions.FindViolations(union);

        Assert.Empty(violations);
    }


    [Theory]
    // Domain unions
    [InlineData(typeof(BadUnionClasses.DomainWithConverter), "DomainWithConverter is a domain union and must not have JSON attributes. Serialize it through a DTO union named DomainWithConverterDto.")]
    [InlineData(typeof(BadUnionClasses.DomainWithDtoCase), "DomainWithDtoCase has the case SquareDto, which is a DTO. A domain union's cases are domain types.")]
    // Cases that are not records with no public setters
    [InlineData(typeof(BadUnionClasses.NonRecordCase), "NonRecordCase has the case NonRecordCaseType, which is not a record.")]
    [InlineData(typeof(BadUnionClasses.SetterCase), "SetterCase has the case SetterCaseType, whose property N has a setter that is not init-only.")]
    [InlineData(typeof(BadUnionClasses.FieldCase), "FieldCase has the case FieldCaseType, whose field N is public and not read-only.")]
    // Declarations
    [InlineData(typeof(BadUnionClasses.Unsealed), "Unsealed must be sealed.")]
    [InlineData(typeof(BadUnionClasses.MissingUnionMarker), "MissingUnionMarker must have the [Union] attribute.")]
    [InlineData(typeof(BadUnionClasses.NotUnionBase), "NotUnionBase must derive from UnionBase.")]
    // DTO unions
    [InlineData(typeof(BadUnionClasses.NoConverterDto), "NoConverterDto must have [JsonConverter(typeof(UnionJsonConverter))].")]
    [InlineData(typeof(BadUnionClasses.DomainCaseDto), "DomainCaseDto has the case Circle, which is not a DTO. A DTO union's cases are DTOs.")]
    public void
    FindViolations_WhenUnionBreaksOneConvention_ReturnsOnlyThatViolation(
        Type union,
        string expected
    )
    {
        IReadOnlyList<string> violations = UnionConventions.FindViolations(union);

        Assert.Equal(expected, Assert.Single(violations));
    }


    [Fact]
    public void FindViolations_WhenCaseIsAMutableClass_ReportsBothProblems()
    {
        IReadOnlyList<string> violations = UnionConventions.FindViolations(typeof(BadUnionClasses.MutableClassCase));

        Assert.Contains("MutableClassCase has the case MutableClassCaseType, which is not a record.", violations);
        Assert.Contains(
            "MutableClassCase has the case MutableClassCaseType, whose property N has a setter that is not init-only.",
            violations);
    }

}
