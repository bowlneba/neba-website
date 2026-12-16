using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

using Neba.Api.Database;
using Neba.Api.Database.Configurations;
using Neba.Api.Features.Bowlers.Domain;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Database.Configurations;

[UnitTest]
[Component("Bowlers")]
public sealed class BowlerSsnConfigurationTests
{
    private static readonly StoreObjectIdentifier Table = StoreObjectIdentifier.Table("bowler_ssns", AppDbContext.FinancialSchema);

    private readonly IEntityType _ssnType;
    private readonly IEntityType _valueType;

    public BowlerSsnConfigurationTests()
    {
        // The connection is never opened; only the model is read. Npgsql and snake case, so names match the database.
        using var context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=unused")
            .UseSnakeCaseNamingConvention()
            .Options);

        // The design-time model: check constraints and index annotations are not in the read-optimized one.
        var model = context.GetService<IDesignTimeModel>().Model;

        _ssnType = model.FindEntityType(typeof(BowlerSsn))!;
        _valueType = _ssnType.FindNavigation(nameof(BowlerSsn.Ssn))!.TargetEntityType;
    }

    [Fact(DisplayName = "BowlerSsn should map to bowler_ssns in the financial schema")]
    public void Configure_ShouldMapToBowlerSsnsTable()
    {
        // Arrange

        // Act
        var table = _ssnType.GetTableName();

        // Assert
        table.ShouldBe("bowler_ssns");
        _ssnType.GetSchema().ShouldBe(AppDbContext.FinancialSchema);
    }

    [Fact(DisplayName = "The primary key should be BowlerId alone, with no shadow id")]
    public void Configure_ShouldKeyOnBowlerId()
    {
        // Arrange

        // Act
        var key = _ssnType.FindPrimaryKey()!;

        // Assert
        key.Properties.ShouldHaveSingleItem().Name.ShouldBe(nameof(BowlerSsn.BowlerId));
        key.GetName().ShouldBe("pk_bowler_ssns");
        _ssnType.FindProperty(ShadowIdConfiguration.DefaultPropertyName).ShouldBeNull();
    }

    [Fact(DisplayName = "bowler_id should be character(26), not nullable and never generated")]
    public void Configure_ShouldConfigureBowlerIdColumn()
    {
        // Arrange

        // Act
        var property = _ssnType.FindProperty(nameof(BowlerSsn.BowlerId))!;

        // Assert
        property.GetColumnName(Table).ShouldBe(BowlerConfiguration.ForeignKeyName);
        property.GetMaxLength().ShouldBe(26);
        property.IsFixedLength().ShouldBe(true);
        property.IsNullable.ShouldBeFalse();
        property.ValueGenerated.ShouldBe(ValueGenerated.Never);
    }

    [Fact(DisplayName = "The bowler foreign key should target Bowler.Id, cascade, and have no navigation at either end")]
    public void Configure_ShouldConfigureBowlerForeignKey()
    {
        // Arrange

        // Act
        var foreignKey = _ssnType.GetForeignKeys().ShouldHaveSingleItem();

        // Assert
        foreignKey.PrincipalEntityType.ClrType.ShouldBe(typeof(Bowler));
        foreignKey.PrincipalKey.Properties.ShouldHaveSingleItem().Name.ShouldBe(nameof(Bowler.Id));
        foreignKey.Properties.ShouldHaveSingleItem().Name.ShouldBe(nameof(BowlerSsn.BowlerId));
        foreignKey.DeleteBehavior.ShouldBe(DeleteBehavior.Cascade);
        foreignKey.IsUnique.ShouldBeTrue();
        foreignKey.DependentToPrincipal.ShouldBeNull();
        foreignKey.PrincipalToDependent.ShouldBeNull();
        foreignKey.GetConstraintName().ShouldBe("fk_bowler_ssns_bowlers_bowler_id");
    }

    [Fact(DisplayName = "The SSN should be required, with NOT NULL ssn_encrypted text and ssn_hash of 44 characters")]
    public void Configure_ShouldMapRequiredSsnColumns()
    {
        // Arrange
        var value = _valueType.FindProperty("Value")!;
        var hash = _valueType.FindProperty("Hash")!;

        // Act
        var ownership = _valueType.FindOwnership()!;

        // Assert
        ownership.IsRequiredDependent.ShouldBeTrue();
        value.GetColumnName(Table).ShouldBe("ssn_encrypted");
        value.GetColumnType().ShouldBe("text");
        value.IsColumnNullable(Table).ShouldBeFalse();
        hash.GetColumnName(Table).ShouldBe("ssn_hash");
        hash.GetMaxLength().ShouldBe(EncryptedValueConfiguration.HashLength);
        hash.IsColumnNullable(Table).ShouldBeFalse();
    }

    [Fact(DisplayName = "The owned SSN's key should share bowler_id as character(26)")]
    public void Configure_ShouldShareBowlerIdColumnWithOwnedKey()
    {
        // Arrange

        // Act
        var ownedKey = _valueType.FindPrimaryKey()!.Properties.ShouldHaveSingleItem();

        // Assert
        ownedKey.GetColumnName(Table).ShouldBe(BowlerConfiguration.ForeignKeyName);
        ownedKey.GetColumnType(Table).ShouldBe("character(26)");
    }

    [Fact(DisplayName = "ssn_hash should have a unique index with no filter and nulls distinct")]
    public void Configure_ShouldIndexHashUniquely()
    {
        // Arrange

        // Act
        var index = _valueType.GetIndexes().ShouldHaveSingleItem();

        // Assert
        index.IsUnique.ShouldBeTrue();
        index.Properties.ShouldHaveSingleItem().Name.ShouldBe("Hash");
        index.GetFilter().ShouldBeNull();
        index.FindAnnotation("Npgsql:NullsDistinct")!.Value.ShouldBe(true);
        index.GetDatabaseName().ShouldBe("ix_bowler_ssns_ssn_hash");
    }

    [Fact(DisplayName = "ck_bowler_ssns_ssn_present should require ciphertext and a 44-character hash")]
    public void Configure_ShouldAddSsnPresentCheckConstraint()
    {
        // Arrange

        // Act
        var constraint = _ssnType.GetCheckConstraints().ShouldHaveSingleItem();

        // Assert
        constraint.Name.ShouldBe("ck_bowler_ssns_ssn_present");
        constraint.Sql.ShouldBe("ssn_encrypted <> '' AND char_length(ssn_hash) = 44");
    }
}