using ErrorOr;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Database;
using Neba.Api.Features.Fines.CreateFineTemplate;
using Neba.Api.Features.Fines.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Fines;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Fines.CreateFineTemplate;

[IntegrationTest]
[Component("Fines")]
public sealed class CreateFineTemplateCommandHandlerTests(AppDbContextFixture fixture)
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

    private readonly FakeLogger<CreateFineTemplateCommandHandler> _logger = new();

    private Task<ErrorOr<FineTemplateId>> HandleAsync(string name)
        => new CreateFineTemplateCommandHandler(_dbContext, _logger)
            .HandleAsync(
                new CreateFineTemplateCommand { Name = name, Description = "What happened.", DefaultAmount = 5m },
                TestContext.Current.CancellationToken);

    [Fact(DisplayName = "HandleAsync should save the new fine")]
    public async Task HandleAsync_ShouldSave_WhenNameIsFree()
    {
        // Arrange

        // Act
        var result = await HandleAsync("Late arrival");

        // Assert
        var saved = await _dbContext.FineTemplates.AsNoTracking()
            .SingleAsync(t => t.Id == result.Value, TestContext.Current.CancellationToken);
        saved.Name.ShouldBe("Late arrival");
        saved.DefaultAmount.ShouldBe(5m);
    }

    [Fact(DisplayName = "HandleAsync should refuse a name that differs only by case")]
    public async Task HandleAsync_ShouldRefuse_WhenNameDiffersOnlyByCase()
    {
        // Arrange
        await SeedAsync("Conduct");

        // Act
        var result = await HandleAsync("CONDUCT");

        // Assert
        result.FirstError.ShouldBe(FineTemplateErrors.NameTaken);
        _logger.LatestRecord.Message.ShouldContain("already has a fine with this name");
    }

    [Fact(DisplayName = "HandleAsync should save nothing when the fine is invalid")]
    public async Task HandleAsync_ShouldSaveNothing_WhenInvalid()
    {
        // Arrange

        // Act
        var result = await HandleAsync(" ");

        // Assert
        result.FirstError.ShouldBe(FineTemplateErrors.NameRequired);
        (await _dbContext.FineTemplates.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(0);
    }
}