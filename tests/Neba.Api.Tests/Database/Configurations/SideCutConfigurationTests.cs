using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Database;
using Neba.Api.Database.Configurations;
using Neba.Api.Database.Interceptors;
using Neba.Api.Database.Options;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Database.Configurations;

[UnitTest]
[Component("Tournaments")]
public sealed class SideCutConfigurationTests
{
    private readonly IEntityType _sideCutType;
    private readonly IEntityType _criteriaGroupType;

    public SideCutConfigurationTests()
    {
        var interceptor = new SlowQueryInterceptor(NullLogger<SlowQueryInterceptor>.Instance, new SlowQueryOptions());
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite("Data Source=:memory:")
            .AddInterceptors(interceptor)
            .Options;

        using var context = new AppDbContext(options);
        _sideCutType = context.Model.FindEntityType(typeof(SideCut))!;
        _criteriaGroupType = _sideCutType
            .FindNavigation(nameof(SideCut.CriteriaGroups))!.TargetEntityType;
    }

    [Fact(DisplayName = "maps to side_cuts table in app schema")]
    public void Configure_ShouldMapToSideCutsTable()
    {
        // Act & Assert
        _sideCutType.GetTableName().ShouldBe("side_cuts");
        _sideCutType.GetSchema().ShouldBe(AppDbContext.DefaultSchema);
    }

    [Fact(DisplayName = "domain_id is char(26), not nullable, value generated never")]
    public void Configure_ShouldConfigureDomainIdColumn()
    {
        // Arrange
        // Act
        var property = _sideCutType.FindProperty(nameof(SideCut.Id))!;

        // Assert
        property.FindAnnotation(RelationalAnnotationNames.ColumnName)!.Value.ShouldBe("domain_id");
        property.GetMaxLength().ShouldBe(26);
        property.IsFixedLength().ShouldBe(true);
        property.ValueGenerated.ShouldBe(ValueGenerated.Never);
        property.IsNullable.ShouldBeFalse();
    }

    [Fact(DisplayName = "domain_id is an alternate key")]
    public void Configure_ShouldConfigureDomainIdAsAlternateKey()
    {
        // Arrange
        // Act
        var alternateKey = _sideCutType.GetKeys()
            .Where(k => !k.IsPrimaryKey())
            .FirstOrDefault(k => k.Properties.Any(p => p.Name == nameof(SideCut.Id)));

        // Assert
        alternateKey.ShouldNotBeNull();
    }

    [Fact(DisplayName = "name is varchar(31), not nullable")]
    public void Configure_ShouldConfigureNameColumn()
    {
        // Arrange
        // Act
        var property = _sideCutType.FindProperty(nameof(SideCut.Name))!;

        // Assert
        property.GetMaxLength().ShouldBe(31);
        property.IsNullable.ShouldBeFalse();
    }

    [Fact(DisplayName = "display_order is not nullable")]
    public void Configure_ShouldConfigureDisplayOrderColumn()
    {
        // Arrange
        // Act
        var property = _sideCutType.FindProperty(nameof(SideCut.DisplayOrder))!;

        // Assert
        property.IsNullable.ShouldBeFalse();
    }

    [Fact(DisplayName = "name is unique")]
    public void Configure_ShouldIndexNameAsUnique()
    {
        // Arrange
        // Act
        var index = _sideCutType.GetIndexes()
            .Single(i => i.Properties.Any(p => p.Name == nameof(SideCut.Name)));

        // Assert
        index.IsUnique.ShouldBeTrue();
    }

    [Fact(DisplayName = "abbreviation is required, at most 3 long and unique")]
    public void Configure_ShouldConfigureAbbreviationColumn()
    {
        // Arrange
        // Act
        var property = _sideCutType.FindProperty(nameof(SideCut.Abbreviation))!;
        var index = _sideCutType.GetIndexes()
            .Single(i => i.Properties.Any(p => p.Name == nameof(SideCut.Abbreviation)));

        // Assert
        property.IsNullable.ShouldBeFalse();
        property.GetMaxLength().ShouldBe(3);
        index.IsUnique.ShouldBeTrue();
    }

    [Fact(DisplayName = "color_indicator is not nullable and has a value converter")]
    public void Configure_ShouldConfigureColorIndicatorColumn()
    {
        // Arrange
        // Act
        var property = _sideCutType.FindProperty(nameof(SideCut.Indicator))!;

        // Assert
        property.FindAnnotation(RelationalAnnotationNames.ColumnName)!.Value.ShouldBe("color_indicator");
        property.IsNullable.ShouldBeFalse();
        property.GetValueConverter().ShouldNotBeNull();
    }

    [Fact(DisplayName = "logical_operator is not nullable")]
    public void Configure_ShouldConfigureLogicalOperatorColumn()
    {
        // Arrange
        // Act
        var property = _sideCutType.FindProperty(nameof(SideCut.LogicalOperator))!;

        // Assert
        property.IsNullable.ShouldBeFalse();
    }

    [Fact(DisplayName = "active is not nullable")]
    public void Configure_ShouldConfigureActiveColumn()
    {
        // Arrange
        // Act
        var property = _sideCutType.FindProperty(nameof(SideCut.Active))!;

        // Assert
        property.IsNullable.ShouldBeFalse();
    }

    [Fact(DisplayName = "criteria groups navigation uses side_cut_id foreign key")]
    public void Configure_ShouldConfigureCriteriaGroupsForeignKey()
    {
        // Arrange
        // Act
        var fk = _criteriaGroupType.GetForeignKeys()
            .FirstOrDefault(f => f.Properties.Any(p => p.Name == SideCutConfiguration.ForeignKey));

        // Assert
        fk.ShouldNotBeNull();
    }

    [Fact(DisplayName = "criteria groups cascade on delete")]
    public void Configure_ShouldCascadeDeleteCriteriaGroups()
    {
        // Arrange
        // Act
        var fk = _criteriaGroupType.GetForeignKeys()
            .FirstOrDefault(f => f.Properties.Any(p => p.Name == SideCutConfiguration.ForeignKey));

        // Assert
        fk!.DeleteBehavior.ShouldBe(DeleteBehavior.Cascade);
    }
}