using Audit.EntityFramework;

using Neba.Api.Compliance;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Compliance;

[UnitTest]
[Component("Auditing")]
public sealed class AuditEntryScrubberTests
{
    private static EventEntry EntryWith(string column, object? original, object? current)
        => new()
        {
            ColumnValues = new Dictionary<string, object> { [column] = current! },
            PrimaryKey = new Dictionary<string, object> { [column] = current! },
            Changes = [new EventEntryChange { ColumnName = column, OriginalValue = original, NewValue = current }]
        };

    private static Dictionary<string, AuditSensitivity> Columns(string column, AuditSensitivity sensitivity)
        => new() { [column] = sensitivity };

    [Fact(DisplayName = "Apply should leave a public column unchanged everywhere")]
    public void Apply_ShouldKeepValues_WhenColumnIsPublic()
    {
        // Arrange
        var entry = EntryWith("name", "Pat", "Sam");

        // Act
        AuditEntryScrubber.Apply(entry, Columns("name", AuditSensitivity.Public));

        // Assert
        entry.ColumnValues["name"].ShouldBe("Sam");
        entry.PrimaryKey["name"].ShouldBe("Sam");
        entry.Changes[0].OriginalValue.ShouldBe("Pat");
        entry.Changes[0].NewValue.ShouldBe("Sam");
    }

    [Fact(DisplayName = "Apply should mask a personal text column everywhere")]
    public void Apply_ShouldMaskValues_WhenColumnIsPersonal()
    {
        // Arrange
        var entry = EntryWith("email", "pat@a.com", "sam@a.com");

        // Act
        AuditEntryScrubber.Apply(entry, Columns("email", AuditSensitivity.Personal));

        // Assert
        entry.ColumnValues["email"].ShouldBe("s********");
        entry.PrimaryKey["email"].ShouldBe("s********");
        entry.Changes[0].OriginalValue.ShouldBe("p********");
        entry.Changes[0].NewValue.ShouldBe("s********");
    }

    [Fact(DisplayName = "Apply should replace a personal date with a fixed mask")]
    public void Apply_ShouldUseFixedMask_WhenPersonalValueIsADate()
    {
        // Arrange
        var entry = EntryWith("date_of_birth", new DateOnly(1971, 3, 14), new DateOnly(1972, 4, 15));

        // Act
        AuditEntryScrubber.Apply(entry, Columns("date_of_birth", AuditSensitivity.Personal));

        // Assert
        entry.ColumnValues["date_of_birth"].ShouldBe("***");
        entry.Changes[0].OriginalValue.ShouldBe("***");
        entry.Changes[0].NewValue.ShouldBe("***");
    }

    [Fact(DisplayName = "Apply should keep a null personal value null")]
    public void Apply_ShouldKeepNull_WhenPersonalValueIsNull()
    {
        // Arrange
        var entry = EntryWith("email", null, null);

        // Act
        AuditEntryScrubber.Apply(entry, Columns("email", AuditSensitivity.Personal));

        // Assert
        entry.ColumnValues["email"].ShouldBeNull();
        entry.Changes[0].OriginalValue.ShouldBeNull();
        entry.Changes[0].NewValue.ShouldBeNull();
    }

    [Fact(DisplayName = "Apply should redact a private value and keep its column")]
    public void Apply_ShouldRedact_WhenColumnIsPrivate()
    {
        // Arrange
        var entry = EntryWith("password_hash", "old-hash", "new-hash");

        // Act
        AuditEntryScrubber.Apply(entry, Columns("password_hash", AuditSensitivity.Private));

        // Assert
        entry.ColumnValues["password_hash"].ShouldBe(AuditEntryScrubber.Redacted);
        entry.PrimaryKey["password_hash"].ShouldBe(AuditEntryScrubber.Redacted);
        entry.Changes[0].OriginalValue.ShouldBe(AuditEntryScrubber.Redacted);
        entry.Changes[0].NewValue.ShouldBe(AuditEntryScrubber.Redacted);
    }

    [Fact(DisplayName = "Apply should redact a column that matches no property and keep its name")]
    public void Apply_ShouldRedact_WhenColumnIsUnknown()
    {
        // Arrange
        var entry = EntryWith("mystery", "before", "after");

        // Act
        AuditEntryScrubber.Apply(entry, new Dictionary<string, AuditSensitivity>());

        // Assert
        entry.ColumnValues["mystery"].ShouldBe(AuditEntryScrubber.Redacted);
        entry.PrimaryKey["mystery"].ShouldBe(AuditEntryScrubber.Redacted);
        entry.Changes[0].ColumnName.ShouldBe("mystery");
        entry.Changes[0].OriginalValue.ShouldBe(AuditEntryScrubber.Redacted);
        entry.Changes[0].NewValue.ShouldBe(AuditEntryScrubber.Redacted);
    }

    [Theory(DisplayName = "Apply should give the same result when run twice")]
    [InlineData((int)AuditSensitivity.Public, TestDisplayName = "Public")]
    [InlineData((int)AuditSensitivity.Personal, TestDisplayName = "Personal")]
    [InlineData((int)AuditSensitivity.Private, TestDisplayName = "Private")]
    public void Apply_ShouldBeRepeatable_WhenRunTwice(int sensitivity)
    {
        // Arrange
        var columns = Columns("email", (AuditSensitivity)sensitivity);
        var entry = EntryWith("email", "pat@a.com", "sam@a.com");
        AuditEntryScrubber.Apply(entry, columns);
        var first = (entry.ColumnValues["email"], entry.Changes[0].OriginalValue, entry.Changes[0].NewValue);

        // Act
        AuditEntryScrubber.Apply(entry, columns);

        // Assert
        (entry.ColumnValues["email"], entry.Changes[0].OriginalValue, entry.Changes[0].NewValue).ShouldBe(first);
    }

    [Fact(DisplayName = "Apply should drop the entity object and validation results")]
    public void Apply_ShouldClearEntityAndValidationResults()
    {
        // Arrange
        var entry = new EventEntry
        {
            Entity = new object(),
            ValidationResults = ["pat@a.com is invalid"]
        };

        // Act
        AuditEntryScrubber.Apply(entry, new Dictionary<string, AuditSensitivity>());

        // Assert
        entry.Entity.ShouldBeNull();
        entry.ValidationResults.ShouldBeNull();
    }
}