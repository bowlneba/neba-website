using ArchUnitNET.Domain;
using ArchUnitNET.Loader;

using Neba.Api.Database;
using Neba.Api.Database.Configurations;
using Neba.Api.Features.Bowlers;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Architecture;

[UnitTest]
[Component("Architecture")]
public sealed class BowlerSsnAccessTests
{
    private static readonly ArchUnitNET.Domain.Architecture Api =
        new ArchLoader().LoadAssemblies(typeof(AppDbContext).Assembly).Build();

    private static readonly Lazy<ArchUnitNET.Domain.Architecture> Tests =
        new(() => new ArchLoader().LoadAssemblies(typeof(BowlerSsnAccessTests).Assembly).Build());

    // Nested and compiler-generated types count as the type that declares them.
    private static List<string> FindUsers(IEnumerable<IType> types, string target)
        => [.. types
            .Where(type => type.Dependencies.Any(dependency => dependency.Target.FullName == target))
            .Select(type => type.FullName.Split('+')[0])
            .Where(name => name != target)
            .Distinct()
            .Order()];

    // AppDbContext is listed only for ApplyConfiguration(new BowlerSsnConfiguration()), whose generic argument
    // names the type. It has no DbSet for it.
    // SsnOnFile is the one read outside the store: it selects bowler ids only (SsnOnFileTests pins the SQL).
    // TinSsnReader reads the hash and ciphertext for a TIN check.
    [Fact(DisplayName = "Only BowlerSsnStore, SsnOnFile, TinSsnReader and the BowlerSsn EF mapping should depend on BowlerSsn")]
    public void OnlyTheStoreAndConfiguration_ShouldDependOnBowlerSsn()
    {
        // Arrange
        var target = typeof(BowlerSsn).FullName!;

        // Act
        var users = FindUsers(Api.Types, target);

        // Assert
        users.ShouldBe(
            [typeof(BowlerSsnStore).FullName!, typeof(SsnOnFile).FullName!, typeof(TinSsnReader).FullName!, typeof(BowlerSsnConfiguration).FullName!, typeof(AppDbContext).FullName!],
            ignoreOrder: true);
    }

    [Fact(DisplayName = "SsnOnFile should expose only IQueryable<BowlerId>")]
    public void SsnOnFile_ShouldExposeOnlyBowlerIds()
    {
        // Arrange
        var publicMembers = typeof(SsnOnFile)
            .GetMembers(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly)
            .Where(member => member.MemberType is System.Reflection.MemberTypes.Property or System.Reflection.MemberTypes.Method
                && !(member is System.Reflection.MethodInfo { IsSpecialName: true }))
            .ToList();

        // Act
        var property = typeof(SsnOnFile).GetProperty(nameof(SsnOnFile.BowlerIds));

        // Assert
        publicMembers.ShouldHaveSingleItem().Name.ShouldBe(nameof(SsnOnFile.BowlerIds));
        property!.PropertyType.ShouldBe(typeof(IQueryable<BowlerId>));
    }

    [Fact(DisplayName = "The check should find a made-up class that names BowlerSsn inside a nested type")]
    public void FindUsers_ShouldCatchAMadeUpOffender()
    {
        // Arrange
        var testTypes = Tests.Value.Types.Where(t => t.FullName.StartsWith(typeof(MadeUpOffender).FullName!, StringComparison.Ordinal));

        // Act
        var users = FindUsers(testTypes, typeof(BowlerSsn).FullName!);

        // Assert
        users.ShouldBe([typeof(MadeUpOffender).FullName!.Split('+')[0]]);
    }

    internal static class MadeUpOffender
    {
        internal static class Nested
        {
            internal static BowlerSsn? Pick(IEnumerable<BowlerSsn> all) => all.FirstOrDefault();
        }
    }
}