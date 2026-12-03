using Microsoft.EntityFrameworkCore;

using Neba.Api.Compliance;
using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Compliance;

[UnitTest]
[Component("Auditing")]
public sealed class BowlerColumnClassificationTests
{
    private static IReadOnlyDictionary<string, AuditSensitivity> BowlerColumns()
    {
        // The connection is never opened; only the model is read.
        using var context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=unused")
            .UseSnakeCaseNamingConvention()
            .Options);

        return AuditColumnClassification.For(context.Model.FindEntityType(typeof(Bowler))!);
    }

    [Theory(DisplayName = "Each bowler address, email and saved Software text column should be Personal")]
    [InlineData("street", TestDisplayName = "street")]
    [InlineData("unit", TestDisplayName = "unit")]
    [InlineData("city", TestDisplayName = "city")]
    [InlineData("region", TestDisplayName = "region")]
    [InlineData("country", TestDisplayName = "country")]
    [InlineData("postal_code", TestDisplayName = "postal_code")]
    [InlineData("latitude", TestDisplayName = "latitude")]
    [InlineData("longitude", TestDisplayName = "longitude")]
    [InlineData("email_address", TestDisplayName = "email_address")]
    [InlineData("legacy_address_text", TestDisplayName = "legacy_address_text")]
    [InlineData("software_previous_address_text", TestDisplayName = "software_previous_address_text")]
    public void For_ShouldClassifyBowlerContactColumn_AsPersonal(string column)
    {
        // Arrange

        // Act
        var columns = BowlerColumns();

        // Assert
        columns.ShouldContainKey(column);
        columns[column].ShouldBe(AuditSensitivity.Personal);
    }

    [Fact(DisplayName = "The bowler is_deceased column should be Private")]
    public void For_ShouldClassifyIsDeceased_AsPrivate()
    {
        // Arrange

        // Act
        var columns = BowlerColumns();

        // Assert
        columns.ShouldContainKey("is_deceased");
        columns["is_deceased"].ShouldBe(AuditSensitivity.Private);
    }

    [Theory(DisplayName = "Each bowler verification and send state column should be Public")]
    [InlineData("address_cannot_be_verified", TestDisplayName = "address_cannot_be_verified")]
    [InlineData("software_address_status", TestDisplayName = "software_address_status")]
    [InlineData("software_address_status_at_utc", TestDisplayName = "software_address_status_at_utc")]
    public void For_ShouldClassifyBowlerAddressStateColumn_AsPublic(string column)
    {
        // Arrange

        // Act
        var columns = BowlerColumns();

        // Assert
        columns.ShouldContainKey(column);
        columns[column].ShouldBe(AuditSensitivity.Public);
    }
}
