using System.Reflection;

using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;

using Xunit.v3;

namespace Neba.Api.Tests.Architecture;

[UnitTest]
[Component("Architecture")]
public sealed class DatabaseTestParallelismTests
{
    [Fact(DisplayName = "Database test classes should not share a collection")]
    public void DatabaseTestClasses_ShouldNotShareACollection()
    {
        // Arrange
        Type[] databaseFixtures = [typeof(AppDbContextFixture), typeof(SecurityDbContextFixture), typeof(LegacySqlServerFixture)];

        // Act
        var queued = typeof(DatabaseTestParallelismTests).Assembly.GetTypes()
            .Where(type => type.GetInterfaces().Any(i => i.IsGenericType
                    && i.GetGenericTypeDefinition() == typeof(IClassFixture<>)
                    && databaseFixtures.Contains(i.GetGenericArguments()[0]))
                && type.GetCustomAttributes().OfType<ICollectionAttribute>().Any())
            // These change process-wide audit or Hangfire settings, so they must run one at a time.
            .Where(type => !type.GetCustomAttributes().OfType<ICollectionAttribute>()
                .Any(collection => collection.Name is "AuditConfigurationSequential" or "HangfireSequential"))
            .Select(type => type.FullName)
            .ToList();

        // Assert
        // A collection runs its classes one at a time. Each class already gets its own database from IClassFixture.
        queued.ShouldBeEmpty();
    }
}