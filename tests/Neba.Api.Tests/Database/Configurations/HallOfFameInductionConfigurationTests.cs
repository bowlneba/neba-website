using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

using Neba.Api.Database;
using Neba.Api.Database.Configurations;
using Neba.Api.Database.Converters;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.HallOfFame.Domain;
using Neba.Api.Features.Storage.Domain;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Database.Configurations;

[UnitTest]
[Component("HallOfFame")]
public sealed class HallOfFameInductionConfigurationTests
{
    private readonly IEntityType _inductionType;
    private readonly IComplexType _photoType;

    public HallOfFameInductionConfigurationTests()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;

        using var context = new TestDbContext(options);
        _inductionType = context.Model.FindEntityType(typeof(HallOfFameInduction))!;
        _photoType = _inductionType.FindComplexProperty(nameof(HallOfFameInduction.Photo))!.ComplexType;
    }

    [Fact(DisplayName = "maps to hall_of_fame_inductions table in app schema")]
    public void Configure_ShouldMapToHallOfFameInductionsTable()
    {
        // Act
        var tableName = _inductionType.GetTableName();

        // Assert
        tableName.ShouldBe("hall_of_fame_inductions");
        _inductionType.GetSchema().ShouldBe(AppDbContext.DefaultSchema);
    }

    [Fact(DisplayName = "domain_id is char(26), not nullable, value generated never")]
    public void Configure_ShouldConfigureDomainIdColumn()
    {
        // Act
        var property = _inductionType.FindProperty(nameof(HallOfFameInduction.Id))!;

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
        // Act
        var alternateKey = _inductionType.GetKeys()
            .Where(k => !k.IsPrimaryKey())
            .FirstOrDefault(k => k.Properties.Any(p => p.Name == nameof(HallOfFameInduction.Id)));

        // Assert
        alternateKey.ShouldNotBeNull();
    }

    [Fact(DisplayName = "bowler_id is char(26), not nullable")]
    public void Configure_ShouldConfigureBowlerIdColumn()
    {
        // Act
        var property = _inductionType.FindProperty(nameof(HallOfFameInduction.BowlerId))!;

        // Assert
        property.FindAnnotation(RelationalAnnotationNames.ColumnName)!.Value.ShouldBe(BowlerConfiguration.ForeignKeyName);
        property.GetMaxLength().ShouldBe(26);
        property.IsFixedLength().ShouldBe(true);
        property.ValueGenerated.ShouldBe(ValueGenerated.Never);
        property.IsNullable.ShouldBeFalse();
    }

    [Fact(DisplayName = "bowler_id foreign key targets Bowler.Id")]
    public void Configure_ShouldConfigureBowlerForeignKey()
    {
        // Act
        var foreignKey = _inductionType.GetForeignKeys()
            .FirstOrDefault(fk => fk.Properties.Any(p => p.Name == nameof(HallOfFameInduction.BowlerId)));

        // Assert
        foreignKey.ShouldNotBeNull();
        foreignKey.PrincipalEntityType.ClrType.ShouldBe(typeof(Bowler));
        foreignKey.PrincipalKey.Properties.Select(p => p.Name).ShouldContain(nameof(Bowler.Id));
    }

    [Fact(DisplayName = "induction_year is not nullable")]
    public void Configure_ShouldConfigureYearColumn()
    {
        // Act
        var property = _inductionType.FindProperty(nameof(HallOfFameInduction.Year))!;

        // Assert
        property.FindAnnotation(RelationalAnnotationNames.ColumnName)!.Value.ShouldBe("induction_year");
        property.IsNullable.ShouldBeFalse();
    }

    [Fact(DisplayName = "year has an index")]
    public void Configure_ShouldConfigureYearIndex()
    {
        // Act
        var index = _inductionType.GetIndexes()
            .FirstOrDefault(i => i.Properties.Any(p => p.Name == nameof(HallOfFameInduction.Year)));

        // Assert
        index.ShouldNotBeNull();
    }

    [Fact(DisplayName = "category uses HallOfFameCategoryValueConverter and is not nullable")]
    public void Configure_ShouldConfigureCategoriesColumn()
    {
        // Act
        var property = _inductionType.FindProperty(nameof(HallOfFameInduction.Categories))!;

        // Assert
        property.FindAnnotation(RelationalAnnotationNames.ColumnName)!.Value.ShouldBe("category");
        property.GetValueConverter().ShouldBeOfType<HallOfFameCategoryValueConverter>();
        property.IsNullable.ShouldBeFalse();
    }

    [Fact(DisplayName = "category has a value comparer that compares elements rather than reference")]
    public void Configure_ShouldConfigureCategoriesValueComparer()
    {
        // Arrange
        var property = _inductionType.FindProperty(nameof(HallOfFameInduction.Categories))!;
        var comparer = property.GetValueComparer();

        IReadOnlyCollection<HallOfFameCategory> first = [HallOfFameCategory.SuperiorPerformance, HallOfFameCategory.FriendOfNeba];
        IReadOnlyCollection<HallOfFameCategory> second = [HallOfFameCategory.SuperiorPerformance, HallOfFameCategory.FriendOfNeba];
        IReadOnlyCollection<HallOfFameCategory> different = [HallOfFameCategory.MeritoriousService];

        // Act
        var sameElementsEqual = comparer.Equals(first, second);
        var differentElementsEqual = comparer.Equals(first, different);

        // Assert
        comparer.ShouldNotBeNull();
        sameElementsEqual.ShouldBeTrue();
        differentElementsEqual.ShouldBeFalse();
        comparer.GetHashCode(first).ShouldBe(comparer.GetHashCode(second));
    }

    [Fact(DisplayName = "photo columns use custom names and expected lengths")]
    public void Configure_ShouldConfigurePhotoColumns()
    {
        // Act
        var container = _photoType.FindProperty(nameof(StoredFile.Container))!;
        var path = _photoType.FindProperty(nameof(StoredFile.Path))!;
        var contentType = _photoType.FindProperty(nameof(StoredFile.ContentType))!;
        var sizeInBytes = _photoType.FindProperty(nameof(StoredFile.SizeInBytes))!;

        // Assert
        container.FindAnnotation(RelationalAnnotationNames.ColumnName)!.Value.ShouldBe("photo_container");
        container.GetMaxLength().ShouldBe(63);

        path.FindAnnotation(RelationalAnnotationNames.ColumnName)!.Value.ShouldBe("photo_file_path");
        path.GetMaxLength().ShouldBe(1023);

        contentType.FindAnnotation(RelationalAnnotationNames.ColumnName)!.Value.ShouldBe("photo_content_type");
        contentType.GetMaxLength().ShouldBe(255);

        sizeInBytes.FindAnnotation(RelationalAnnotationNames.ColumnName)!.Value.ShouldBe("photo_size_in_bytes");
    }

    [Fact(DisplayName = "focal point columns use custom names and are nullable")]
    public void Configure_ShouldConfigureFocalPointColumns()
    {
        // Arrange
        var complexProperty = _inductionType.FindComplexProperty(nameof(HallOfFameInduction.PhotoFocalPoint))!;
        var focalPointType = complexProperty.ComplexType;

        // Act
        var x = focalPointType.FindProperty(nameof(PhotoFocalPoint.X))!;
        var y = focalPointType.FindProperty(nameof(PhotoFocalPoint.Y))!;
        var zoom = focalPointType.FindProperty(nameof(PhotoFocalPoint.Zoom))!;

        // Assert
        complexProperty.IsNullable.ShouldBeTrue();
        x.FindAnnotation(RelationalAnnotationNames.ColumnName)!.Value.ShouldBe("photo_focal_x");
        y.FindAnnotation(RelationalAnnotationNames.ColumnName)!.Value.ShouldBe("photo_focal_y");
        zoom.FindAnnotation(RelationalAnnotationNames.ColumnName)!.Value.ShouldBe("photo_zoom");
    }

    [Fact(DisplayName = "year and bowler_id form an alternate key")]
    public void Configure_ShouldConfigureYearAndBowlerIdAlternateKey()
    {
        // Act
        var alternateKey = _inductionType.GetKeys()
            .Where(k => !k.IsPrimaryKey())
            .FirstOrDefault(k =>
                k.Properties.Count == 2 &&
                k.Properties.Any(p => p.Name == nameof(HallOfFameInduction.Year)) &&
                k.Properties.Any(p => p.Name == nameof(HallOfFameInduction.BowlerId)));

        // Assert
        alternateKey.ShouldNotBeNull();
    }

    private sealed class TestDbContext(DbContextOptions<TestDbContext> options)
        : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Bowler>(bowler =>
            {
                bowler.Ignore(x => x.Name);
                bowler.Ignore(x => x.Gender);
                bowler.Ignore(x => x.Address);
                bowler.Ignore(x => x.EmailAddress);
                bowler.Ignore(x => x.SoftwareAddressStatus);

                bowler.Property(x => x.Id)
                    .IsUlid<BowlerId, UlidTypedIdConverter<BowlerId>>();

                bowler.HasKey(x => x.Id);
            });

            modelBuilder.ApplyConfiguration(new HallOfFameInductionConfiguration());

            modelBuilder.Entity<HallOfFameInduction>()
                .Property(x => x.Id)
                .HasConversion<UlidTypedIdConverter<HallOfFameId>>();

            modelBuilder.Entity<HallOfFameInduction>()
                .Property(x => x.BowlerId)
                .HasConversion<UlidTypedIdConverter<BowlerId>>();
        }
    }
}