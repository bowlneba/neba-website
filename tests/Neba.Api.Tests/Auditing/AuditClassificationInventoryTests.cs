using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

using Neba.Api.Auditing;
using Neba.Api.Compliance;
using Neba.Api.Database;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Auditing;

[UnitTest]
[Component("Auditing")]
public sealed class AuditClassificationInventoryTests
{
    private static AppDbContext AppContext()
        => new(new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=unused").UseSnakeCaseNamingConvention().Options);

    private static SecurityDbContext SecurityContext()
        => new(new DbContextOptionsBuilder<SecurityDbContext>()
            .UseNpgsql("Host=unused").UseSnakeCaseNamingConvention().Options);

    [Fact(DisplayName = "Every entity and audited column should match the approved classification inventory")]
    public async Task Inventory_ShouldMatchApprovedClassifications()
    {
        // Arrange
        await using var app = AppContext();
        await using var security = SecurityContext();

        // Act
        var inventory = Describe("app", app.Model, AuditingConfiguration.AppDbContextAuditedTypes)
            .Concat(Describe("security", security.Model, AuditingConfiguration.SecurityDbContextAuditedTypes))
            .ToList();

        // Assert
        await Verify(inventory);
    }

    [Fact(DisplayName = "Every owned type of an audited entity should be audited")]
    public void OwnedTypes_ShouldBeAudited_WhenTheirOwnerIs()
    {
        // Arrange
        using var app = AppContext();

        // Act
        var missing = app.Model.GetEntityTypes()
            .Where(type => type.FindOwnership() is { } ownership
                && AuditingConfiguration.AppDbContextAuditedTypes.Contains(ownership.PrincipalEntityType.ClrType)
                && !AuditingConfiguration.AppDbContextAuditedTypes.Contains(type.ClrType))
            .Select(type => type.Name)
            .ToList();

        // Assert
        missing.ShouldBeEmpty();
    }

    private static IEnumerable<string> Describe(string context, IModel model, IReadOnlyList<Type> audited)
        => model.GetEntityTypes()
            .OrderBy(type => type.Name, StringComparer.Ordinal)
            .SelectMany(type => audited.Contains(type.ClrType)
                ? AuditColumnClassification.For(type)
                    .OrderBy(column => column.Key, StringComparer.Ordinal)
                    .Select(column => $"{context} | {type.Name} | {column.Key} | {column.Value}")
                : [$"{context} | {type.Name} | not audited"]);
}