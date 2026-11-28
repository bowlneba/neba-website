using Neba.TestFactory.Attributes;
using Neba.TestFactory.Series;

namespace Neba.Api.Tests.TestFactory.Series;

[UnitTest]
[Component("Series")]
public sealed class SeriesPrizeDtoFactoryTests
{
    [Fact(DisplayName = "SeriesPrizeDtoFactory Create should return the defaults with no arguments")]
    public void SeriesPrizeDtoFactory_Create_ShouldReturnDefaults()
    {
        // Arrange

        // Act
        var prize = SeriesPrizeDtoFactory.Create();

        // Assert
        prize.Position.ShouldBe(SeriesPrizeDtoFactory.ValidPosition);
        prize.Amount.ShouldBe(SeriesPrizeDtoFactory.ValidAmount);
    }

    [Fact(DisplayName = "SeriesPrizeDtoFactory Bogus should return the requested count, by position from 1")]
    public void SeriesPrizeDtoFactory_Bogus_ShouldReturnRequestedCount()
    {
        // Arrange

        // Act
        var prizes = SeriesPrizeDtoFactory.Bogus(3, 42);

        // Assert
        prizes.Select(p => p.Position).ShouldBe([1, 2, 3]);
        prizes.ShouldAllBe(p => p.Amount > 0);
    }
}
