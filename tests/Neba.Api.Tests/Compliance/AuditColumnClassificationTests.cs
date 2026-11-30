using Microsoft.EntityFrameworkCore;

using Neba.Api.Compliance;
using Neba.Api.Contracts.Compliance;
using Neba.Api.Database.Configurations;
using Neba.Api.Encryption;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Compliance;

[UnitTest]
[Component("Auditing")]
public sealed class AuditColumnClassificationTests
{
    private static IReadOnlyDictionary<string, AuditSensitivity> ColumnsOf<T>()
    {
        // The connection is never opened; only the model is read.
        using var context = new ClassifiedContext(new DbContextOptionsBuilder<ClassifiedContext>()
            .UseNpgsql("Host=unused")
            .Options);

        return AuditColumnClassification.For(context.Model.GetEntityTypes().Single(type => type.ClrType == typeof(T)));
    }

    [Fact(DisplayName = "A property attribute should classify its column")]
    public void For_ShouldClassifyColumn_FromPropertyAttribute()
    {
        // Arrange

        // Act
        var columns = ColumnsOf<Member>();

        // Assert
        columns["Nickname"].ShouldBe(AuditSensitivity.Public);
        columns["Email"].ShouldBe(AuditSensitivity.Personal);
        columns["Secret"].ShouldBe(AuditSensitivity.Private);
    }

    [Fact(DisplayName = "An owned navigation attribute should cover its columns but not its shadow key")]
    public void For_ShouldInheritFromOwnedNavigation_ExceptForShadowKey()
    {
        // Arrange

        // Act
        var columns = ColumnsOf<Contact>();

        // Assert
        columns["Label"].ShouldBe(AuditSensitivity.Personal);
        columns["MemberId"].ShouldBe(AuditSensitivity.Public);
    }

    [Fact(DisplayName = "A nested owned type should inherit from the top navigation")]
    public void For_ShouldInheritFromTopNavigation_WhenOwnedTypeIsNested()
    {
        // Arrange

        // Act
        var columns = ColumnsOf<Line>();

        // Assert
        columns["Line_Digits"].ShouldBe(AuditSensitivity.Personal);
    }

    [Fact(DisplayName = "Private should beat an inherited personal classification")]
    public void For_ShouldPreferPrivate_OverInheritedPersonal()
    {
        // Arrange

        // Act
        var columns = ColumnsOf<Contact>();

        // Assert
        columns["Pin"].ShouldBe(AuditSensitivity.Private);
    }

    [Fact(DisplayName = "A complex property attribute should cover columns two levels down")]
    public void For_ShouldInheritFromComplexProperty_AtDepthTwo()
    {
        // Arrange

        // Act
        var columns = ColumnsOf<Member>();

        // Assert
        columns["Home_Street"].ShouldBe(AuditSensitivity.Personal);
        columns["Home_Region_Code"].ShouldBe(AuditSensitivity.Personal);
    }

    [Fact(DisplayName = "Both columns of an encrypted value should be private")]
    public void For_ShouldClassifyEncryptedValueColumns_AsPrivate()
    {
        // Arrange

        // Act
        var columns = ColumnsOf<EncryptedValue<BowlerPii>>();

        // Assert
        columns["ssn_encrypted"].ShouldBe(AuditSensitivity.Private);
        columns["ssn_hash"].ShouldBe(AuditSensitivity.Private);
    }

    [Fact(DisplayName = "A shadow property that is not a key should inherit the owner's classification")]
    public void For_ShouldInherit_WhenShadowPropertyIsNotAKey()
    {
        // Arrange

        // Act
        var columns = ColumnsOf<Contact>();

        // Assert
        columns["Note"].ShouldBe(AuditSensitivity.Personal);
    }

    private sealed class Member
    {
        public int Id { get; set; }

        public string? Nickname { get; set; }

        [PersonalData]
        public string? Email { get; set; }

        [PrivateData]
        public string? Secret { get; set; }

        [PersonalData]
        public Contact? Contact { get; set; }

        [PersonalData]
        public Home Home { get; set; } = new();

        public EncryptedValue<BowlerPii>? Ssn { get; set; }
    }

    private sealed class Contact
    {
        public string? Label { get; set; }

        [PrivateData]
        public string? Pin { get; set; }

        public Line? Line { get; set; }
    }

    private sealed class Line
    {
        public string? Digits { get; set; }
    }

    private sealed class Home
    {
        public string? Street { get; set; }

        public Region Region { get; set; } = new();
    }

    private sealed class Region
    {
        public string? Code { get; set; }
    }

    private sealed class ClassifiedContext(DbContextOptions<ClassifiedContext> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
            => modelBuilder.Entity<Member>(member =>
            {
                member.ToTable("members");
                member.OwnsOne(m => m.Contact, contact =>
                {
                    // Its own table, so the shadow key is a column apart from the owner's id.
                    contact.ToTable("member_contacts");
                    contact.Property<string>("Note");
                    contact.OwnsOne(c => c.Line);
                });
                member.ComplexProperty(m => m.Home, home => home.ComplexProperty(h => h.Region));
                member.HasEncryptedValue(m => m.Ssn, "ssn");
            });
    }
}