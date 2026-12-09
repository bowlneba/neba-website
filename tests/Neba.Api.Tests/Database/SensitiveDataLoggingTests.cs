using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Database.Interceptors;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Database;

[UnitTest]
[Component("Encryption")]
public sealed class SensitiveDataLoggingTests
{
    [Fact(DisplayName = "The production AppDbContext should turn on sensitive logging only in a Debug build")]
    public void ProductionOptions_ShouldEnableSensitiveLoggingOnlyInDebug()
    {
        // Arrange
        var builder = WebApplication.CreateSlimBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:bowlneba"] = "Host=localhost;Database=unused;Username=unused"
        });
        builder.AddDatabase();
        // The options factory resolves every interceptor; these are their dependencies. Not verified as a complete list.
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddSingleton<PooledAuditSaveChangesInterceptor>();
        builder.Services.AddSingleton(new Mock<IDomainEventPublisher>(MockBehavior.Strict).Object);
        using var services = builder.Services.BuildServiceProvider();

        // Act
        var options = services.GetRequiredService<DbContextOptions<AppDbContext>>();
        var enabled = options.FindExtension<CoreOptionsExtension>()!.IsSensitiveDataLoggingEnabled;

        // Assert
#if DEBUG
        enabled.ShouldBeTrue();
#else
        enabled.ShouldBeFalse();   // CI runs Release (ci.yml lines 139 and 150), so CI pins the production setting
#endif
    }
}
