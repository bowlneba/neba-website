using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;

using Neba.Api.Contracts;
using Neba.Api.Database;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Architecture;

/// <summary>
/// The API must never use a portal's access policy. Each passes for a holder of any one module's or area's permission,
/// so an endpoint guarded by it would let that person into every other.
/// </summary>
[UnitTest]
[Component("Architecture")]
public sealed class ManagementPortalPolicyTests
{
    private const string PortalPolicyName = "CanAccessManagementPortal";
    private const string TournamentPortalPolicyName = "CanAccessTournamentPortal";

    private static List<string> CompiledStrings(System.Reflection.Assembly assembly)
    {
        using var stream = File.OpenRead(assembly.Location);
        using var executable = new PEReader(stream);
        var metadata = executable.GetMetadataReader();

        var strings = new List<string>();
        for (var handle = MetadataTokens.UserStringHandle(1); !handle.IsNil; handle = metadata.GetNextHandle(handle))
        {
            strings.Add(metadata.GetUserString(handle));
        }

        return strings;
    }

    [Fact(DisplayName = "The API and its contracts should never name the Management Portal policy")]
    public void ApiAssemblies_ShouldNotNamePortalPolicy_WhenCompiled()
    {
        // Arrange
        var strings = CompiledStrings(typeof(AppDbContext).Assembly)
            .Concat(CompiledStrings(typeof(CollectionResponse<>).Assembly));

        // Act
        var uses = strings.Where(value => value.Contains(PortalPolicyName, StringComparison.Ordinal)).ToList();

        // Assert
        uses.ShouldBeEmpty();
    }

    [Fact(DisplayName = "The API and its contracts should never name the Tournament Portal policy")]
    public void ApiAssemblies_ShouldNotNameTournamentPortalPolicy_WhenCompiled()
    {
        // Arrange
        var strings = CompiledStrings(typeof(AppDbContext).Assembly)
            .Concat(CompiledStrings(typeof(CollectionResponse<>).Assembly));

        // Act
        var uses = strings
            .Where(value => value.Contains(TournamentPortalPolicyName, StringComparison.Ordinal))
            .ToList();

        // Assert
        uses.ShouldBeEmpty();
    }

    [Fact(DisplayName = "The check should find a policy name the code does use")]
    public void CompiledStrings_ShouldFindPolicyName_WhenCodeUsesIt()
    {
        // Arrange
        var apiAssembly = typeof(AppDbContext).Assembly;
        var contractsAssembly = typeof(CollectionResponse<>).Assembly;

        // Act
        var apiStrings = CompiledStrings(apiAssembly);
        var contractsStrings = CompiledStrings(contractsAssembly);

        // Assert
        apiStrings.ShouldContain("CanViewSeriesAdvancement");
        contractsStrings.ShouldContain("CanViewSeriesAdvancement");
    }
}