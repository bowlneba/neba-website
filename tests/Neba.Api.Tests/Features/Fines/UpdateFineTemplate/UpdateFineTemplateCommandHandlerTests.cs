using ErrorOr;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Database;
using Neba.Api.Tests.Features.Series;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Features.Fines.UpdateFineTemplate;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Fines;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Fines.UpdateFineTemplate;

[IntegrationTest]
[Component("Fines")]
public sealed class UpdateFineTemplateCommandHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly AppDbContext _dbContext = fixture.CreateDbContext();

    public async ValueTask InitializeAsync()
        => await fixture.ResetAsync();

    public async ValueTask DisposeAsync()
    {
        await fixture.ResetAsync();
        await _dbContext.DisposeAsync();
    }

    private async Task<FineTemplate> SeedAsync(string? name = null, bool isRetired = false)
    {
        var template = FineTemplateFactory.Create(name: name, isRetired: isRetired);
        await using var context = fixture.CreateDbContext();
        context.FineTemplates.Add(template);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        return template;
    }

    private static UpdateFineTemplateCommand Command(FineTemplate template, string? name = null, uint? version = null)
        => new()
        {
            FineTemplateId = template.Id,
            Version = version ?? template.Version,
            Name = name ?? template.Name,
            Description = template.Description,
            DefaultAmount = 15m,
            IsRetired = true
        };

    private Task<ErrorOr<Updated>> HandleAsync(UpdateFineTemplateCommand command, AppDbContext? context = null)
        => new UpdateFineTemplateCommandHandler(context ?? _dbContext, NullLogger<UpdateFineTemplateCommandHandler>.Instance)
            .HandleAsync(command, TestContext.Current.CancellationToken);

    [Fact(DisplayName = "HandleAsync should save the change")]
    public async Task HandleAsync_ShouldSave()
    {
        // Arrange
        var template = await SeedAsync();

        // Act
        var result = await HandleAsync(Command(template));

        // Assert
        result.IsError.ShouldBeFalse();
        var saved = await _dbContext.FineTemplates.AsNoTracking().SingleAsync(TestContext.Current.CancellationToken);
        saved.DefaultAmount.ShouldBe(15m);
        saved.IsRetired.ShouldBeTrue();
    }

    [Fact(DisplayName = "HandleAsync should say a fine that does not exist is not found")]
    public async Task HandleAsync_ShouldReturnNotFound()
    {
        // Arrange
        var template = FineTemplateFactory.Create();

        // Act
        var result = await HandleAsync(Command(template, version: 1));

        // Assert
        result.FirstError.Type.ShouldBe(ErrorType.NotFound);
    }

    [Fact(DisplayName = "HandleAsync should refuse a version that is out of date")]
    public async Task HandleAsync_ShouldRefuse_WhenVersionIsStale()
    {
        // Arrange
        var template = await SeedAsync();

        // Act
        var result = await HandleAsync(Command(template, version: template.Version + 1));

        // Assert
        result.FirstError.ShouldBe(FineTemplateErrors.ConcurrentChange);
    }

    [Fact(DisplayName = "HandleAsync should refuse when someone else saves between the read and the write")]
    public async Task HandleAsync_ShouldRefuse_WhenChangedDuringSave()
    {
        // Arrange
        var template = await SeedAsync();
        await using var context = fixture.CreateDbContext(new BeforeSaveInterceptor(async ct =>
        {
            await using var other = fixture.CreateDbContext();
            await other.Database.ExecuteSqlRawAsync("UPDATE app.fine_templates SET default_amount = 99", ct);
        }));

        // Act
        var result = await HandleAsync(Command(template), context);

        // Assert
        result.FirstError.ShouldBe(FineTemplateErrors.ConcurrentChange);
    }

    [Fact(DisplayName = "HandleAsync should refuse a rename that differs from another fine only by case")]
    public async Task HandleAsync_ShouldRefuse_WhenNameDiffersOnlyByCase()
    {
        // Arrange
        await SeedAsync("Conduct");
        var template = await SeedAsync("Late");

        // Act
        var result = await HandleAsync(Command(template, name: "conduct"));

        // Assert
        result.FirstError.ShouldBe(FineTemplateErrors.NameTaken);
    }
}
