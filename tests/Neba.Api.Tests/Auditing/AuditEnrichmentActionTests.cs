using System.Security.Claims;

using Audit.Core;
using Audit.EntityFramework;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Auditing;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Auditing;

[UnitTest]
[Component("Auditing")]
public sealed class AuditEnrichmentActionTests
{
    [Fact(DisplayName = "Enrich sets ActorId from the authenticated user's NameIdentifier claim")]
    public void Enrich_ShouldSetActorId_FromNameIdentifierClaim()
    {
        // Arrange
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "user-123")], "TestAuth");
        var httpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) };
        var accessor = new HttpContextAccessor { HttpContext = httpContext };
        var sut = new AuditEnrichmentAction(accessor, NullLogger<AuditEnrichmentAction>.Instance);
        var auditEvent = new AuditEvent { CustomFields = [] };

        // Act
        sut.Enrich(auditEvent);

        // Assert
        auditEvent.CustomFields["ActorId"].ShouldBe("user-123");
    }

    [Fact(DisplayName = "Enrich sets ActorId to anonymous when there is no HttpContext")]
    public void Enrich_ShouldSetActorIdToAnonymous_WhenHttpContextIsNull()
    {
        // Arrange
        var accessor = new HttpContextAccessor { HttpContext = null };
        var sut = new AuditEnrichmentAction(accessor, NullLogger<AuditEnrichmentAction>.Instance);
        var auditEvent = new AuditEvent { CustomFields = [] };

        // Act
        sut.Enrich(auditEvent);

        // Assert
        auditEvent.CustomFields["ActorId"].ShouldBe("anonymous");
    }

    [Fact(DisplayName = "Enrich sets CorrelationId from the HttpContext's TraceIdentifier when there is no active Activity")]
    public void Enrich_ShouldSetCorrelationId_FromTraceIdentifier()
    {
        // Arrange
        var httpContext = new DefaultHttpContext { TraceIdentifier = "trace-1" };
        var accessor = new HttpContextAccessor { HttpContext = httpContext };
        var sut = new AuditEnrichmentAction(accessor, NullLogger<AuditEnrichmentAction>.Instance);
        var auditEvent = new AuditEvent { CustomFields = [] };

        // Act
        sut.Enrich(auditEvent);

        // Assert
        auditEvent.CustomFields["CorrelationId"].ShouldBe("trace-1");
    }

    [Fact(DisplayName = "Enrich sets CorrelationId to none when there is no HttpContext")]
    public void Enrich_ShouldSetCorrelationIdToNone_WhenHttpContextIsNull()
    {
        // Arrange
        var accessor = new HttpContextAccessor { HttpContext = null };
        var sut = new AuditEnrichmentAction(accessor, NullLogger<AuditEnrichmentAction>.Instance);
        var auditEvent = new AuditEvent { CustomFields = [] };

        // Act
        sut.Enrich(auditEvent);

        // Assert
        auditEvent.CustomFields["CorrelationId"].ShouldBe("none");
    }

    [Fact(DisplayName = "Enrich prefers the ambient correlation id over the HttpContext's TraceIdentifier")]
    public void Enrich_ShouldPreferAmbientCorrelationId_OverTraceIdentifier()
    {
        // Arrange - simulates a Hangfire background job's EF audit event, where AmbientCorrelationContext
        // carries the correlation id forward from the request that originally enqueued the job, after that
        // request's own HttpContext/Activity are gone.
        using var _ = AmbientCorrelationContext.SetCorrelationId("correlation-from-request");
        var httpContext = new DefaultHttpContext { TraceIdentifier = "trace-1" };
        var accessor = new HttpContextAccessor { HttpContext = httpContext };
        var sut = new AuditEnrichmentAction(accessor, NullLogger<AuditEnrichmentAction>.Instance);
        var auditEvent = new AuditEvent { CustomFields = [] };

        // Act
        sut.Enrich(auditEvent);

        // Assert
        auditEvent.CustomFields["CorrelationId"].ShouldBe("correlation-from-request");
    }

    [Fact(DisplayName = "Enrich does not attempt entity scrubbing for non-EF audit events")]
    public void Enrich_ShouldNotThrow_WhenAuditEventIsNotEntityFramework()
    {
        // Arrange
        var accessor = new HttpContextAccessor { HttpContext = new DefaultHttpContext() };
        var sut = new AuditEnrichmentAction(accessor, NullLogger<AuditEnrichmentAction>.Instance);
        var auditEvent = new AuditEvent { CustomFields = [] };

        // Act
        var exception = Record.Exception(() => sut.Enrich(auditEvent));

        // Assert
        exception.ShouldBeNull();
    }

    [Fact(DisplayName = "Enrich drops every value of an entry with no tracked EF entry")]
    public void Enrich_ShouldRedactEveryValue_WhenEntryHasNoTrackedEntry()
    {
        // Arrange
        var sut = new AuditEnrichmentAction(new HttpContextAccessor(), NullLogger<AuditEnrichmentAction>.Instance);
        var entry = new EventEntry
        {
            ColumnValues = new Dictionary<string, object> { ["email"] = "pat@example.com" },
            PrimaryKey = new Dictionary<string, object> { ["id"] = 1 },
            Changes = [new EventEntryChange { ColumnName = "email", OriginalValue = "sam@example.com", NewValue = "pat@example.com" }]
        };
        var auditEvent = new AuditEventEntityFramework
        {
            CustomFields = [],
            EntityFrameworkEvent = new EntityFrameworkEvent { Entries = [entry] }
        };

        // Act
        sut.Enrich(auditEvent);

        // Assert
        entry.ColumnValues["email"].ShouldBe("[redacted]");
        entry.PrimaryKey["id"].ShouldBe("[redacted]");
        entry.Changes[0].OriginalValue.ShouldBe("[redacted]");
        entry.Changes[0].NewValue.ShouldBe("[redacted]");
    }

    [Fact(DisplayName = "Enrich redacts every value and logs a warning when an entry cannot be scrubbed")]
    public void Enrich_ShouldRedactAndWarn_WhenScrubbingThrows()
    {
        // Arrange - the first read of the columns throws; the fallback's read succeeds.
        var logger = new FakeLogger<AuditEnrichmentAction>();
        var sut = new AuditEnrichmentAction(new HttpContextAccessor(), logger);
        var columnValues = new Mock<IDictionary<string, object>>(MockBehavior.Strict);
        columnValues.SetupSequence(values => values.Keys)
            .Throws<InvalidOperationException>()
            .Returns(["email"]);
        columnValues.Setup(values => values["email"]).Returns("pat@example.com");
        columnValues.SetupSet(values => values["email"] = "[redacted]");
        var auditEvent = new AuditEventEntityFramework
        {
            CustomFields = [],
            EntityFrameworkEvent = new EntityFrameworkEvent
            {
                Entries = [new EventEntry { Name = "Sponsor", ColumnValues = columnValues.Object }]
            }
        };

        // Act
        sut.Enrich(auditEvent);

        // Assert
        columnValues.VerifySet(values => values["email"] = "[redacted]", Times.Once);
        var record = logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Warning);
        record.Message.ShouldContain("Sponsor");
        record.Exception.ShouldBeOfType<InvalidOperationException>();
    }

    [Fact(DisplayName = "Enrich replaces a failed event's error text with the failure summary")]
    public void Enrich_ShouldUseFailureSummary_WhenSaveFailed()
    {
        // Arrange
        var sut = new AuditEnrichmentAction(new HttpContextAccessor(), NullLogger<AuditEnrichmentAction>.Instance);
        var auditEvent = new AuditEventEntityFramework
        {
            CustomFields = new Dictionary<string, object> { ["FailureSummary"] = "DbUpdateException" },
            EntityFrameworkEvent = new EntityFrameworkEvent { Entries = [], ErrorMessage = "pat@example.com" }
        };

        // Act
        sut.Enrich(auditEvent);

        // Assert
        auditEvent.EntityFrameworkEvent.ErrorMessage.ShouldBe("DbUpdateException");
    }

    [Fact(DisplayName = "Enrich redacts a failed event's error text when there is no failure summary")]
    public void Enrich_ShouldRedactErrorMessage_WhenThereIsNoSummary()
    {
        // Arrange
        var sut = new AuditEnrichmentAction(new HttpContextAccessor(), NullLogger<AuditEnrichmentAction>.Instance);
        var auditEvent = new AuditEventEntityFramework
        {
            CustomFields = [],
            EntityFrameworkEvent = new EntityFrameworkEvent { Entries = [], ErrorMessage = "pat@example.com" }
        };

        // Act
        sut.Enrich(auditEvent);

        // Assert
        auditEvent.EntityFrameworkEvent.ErrorMessage.ShouldBe("[redacted]");
    }
}