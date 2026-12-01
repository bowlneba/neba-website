using Microsoft.EntityFrameworkCore;

using Neba.Api.Auditing;
using Neba.TestFactory.Attributes;

using Npgsql;

namespace Neba.Api.Tests.Auditing;

[UnitTest]
[Component("Auditing")]
public sealed class AuditFailureSummaryTests
{
    [Fact(DisplayName = "From should list exception types without any message text")]
    public void From_ShouldListTypeNames_WithoutMessages()
    {
        // Arrange
        var exception = new DbUpdateException(
            "outer pat@example.com",
            new InvalidOperationException("inner pat@example.com"));

        // Act
        var summary = AuditFailureSummary.From(exception);

        // Assert
        summary.ShouldBe("DbUpdateException; InvalidOperationException");
        summary.ShouldNotContain("pat@example.com");
    }

    [Fact(DisplayName = "From should include the PostgreSQL error code and constraint name")]
    public void From_ShouldIncludeSqlStateAndConstraint_WhenPostgresException()
    {
        // Arrange
        var postgres = new PostgresException(
            messageText: "duplicate key pat@example.com",
            severity: "ERROR",
            invariantSeverity: "ERROR",
            sqlState: "23505",
            detail: "Key (email)=(pat@example.com) already exists.",
            constraintName: "ix_users_email");

        // Act
        var summary = AuditFailureSummary.From(new DbUpdateException("failed", postgres));

        // Assert
        summary.ShouldBe("DbUpdateException; PostgresException; SqlState=23505; Constraint=ix_users_email");
    }

    [Fact(DisplayName = "From should leave out the constraint when PostgreSQL names none")]
    public void From_ShouldOmitConstraint_WhenPostgresExceptionHasNone()
    {
        // Arrange
        var postgres = new PostgresException(
            messageText: "deadlock detected",
            severity: "ERROR",
            invariantSeverity: "ERROR",
            sqlState: "40P01");

        // Act
        var summary = AuditFailureSummary.From(postgres);

        // Assert
        summary.ShouldBe("PostgresException; SqlState=40P01");
    }
}