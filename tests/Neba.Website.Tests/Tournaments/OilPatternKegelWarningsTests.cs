using Bunit;

using Neba.Api.Contracts.OilPatterns;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.OilPatterns;
using Neba.Website.Server.Tournaments;

namespace Neba.Website.Tests.Tournaments;

[UnitTest]
[Component("Website.Tournaments.OilPatterns")]
public sealed class OilPatternKegelWarningsTests : IDisposable
{
    private readonly BunitContext _ctx = new();

    public void Dispose() => _ctx.Dispose();

    [Theory(DisplayName = "Each code should have its message")]
    [InlineData(OilPatternKegelWarningCodes.NameMismatch, "Kegel lists this pattern as 'Dead Man's Curve V2'.", TestDisplayName = "name mismatch")]
    [InlineData(OilPatternKegelWarningCodes.NotChecked, "the Kegel ID was not checked.", TestDisplayName = "not checked")]
    public void Render_ShouldSayWhatTheCodeMeans(string code, string message)
    {
        // Arrange
        var warning = OilPatternKegelWarningResponseFactory.Create(code: code);

        // Act
        var cut = _ctx.Render<OilPatternKegelWarnings>(p => p.Add(x => x.Warnings, [warning]));

        // Assert
        cut.Find("[role=status]").TextContent.ShouldContain(message);
    }
}
