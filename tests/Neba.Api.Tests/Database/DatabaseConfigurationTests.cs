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
[Component("LiveUpdates")]
public sealed class DatabaseConfigurationTests
{
    [Fact(DisplayName = "The production AppDbContext should send live updates when it saves")]
    public void AddDatabase_ShouldAddTheLiveUpdateInterceptor()
    {
        // Arrange
        var builder = WebApplication.CreateSlimBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:bowlneba"] = "Host=localhost;Database=unused;Username=unused"
        });
        builder.AddDatabase();
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddSingleton<PooledAuditSaveChangesInterceptor>();
        builder.Services.AddSingleton(new Mock<IDomainEventPublisher>(MockBehavior.Strict).Object);
        using var services = builder.Services.BuildServiceProvider();

        // Act
        var options = services.GetRequiredService<DbContextOptions<AppDbContext>>();

        // Assert
        options.FindExtension<CoreOptionsExtension>()!.Interceptors
            .ShouldNotBeNull()
            .ShouldContain(interceptor => interceptor is LiveUpdateInterceptor);
    }
}