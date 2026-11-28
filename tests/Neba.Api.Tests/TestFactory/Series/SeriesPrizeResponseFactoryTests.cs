using Neba.TestFactory.Attributes;
using Neba.TestFactory.Series;

namespace Neba.Api.Tests.TestFactory.Series;

[UnitTest]
[Component("Series")]
public sealed class SeriesPrizeResponseFactoryTests
{
    [Fact(DisplayName = "SeriesPrizeResponseFactory Create should return the defaults with no arguments")]
    public void SeriesPrizeResponseFactory_Create_ShouldReturnDefaults()
    {
        // Arrange

        // Act
        var prize = SeriesPrizeResponseFactory.Create();

        // Assert
        prize.Position.ShouldBe(SeriesPrizeResponseFactory.ValidPosition);
        prize.Amount.ShouldBe(SeriesPrizeResponseFactory.ValidAmount);
    }

    [Fact(DisplayName = "SeriesPrizeResponseFactory Bogus should return the requested count, by position from 1")]
    public void SeriesPrizeResponseFactory_Bogus_ShouldReturnRequestedCount()
    {
        // Arrange

        // Act
        var prizes = SeriesPrizeResponseFactory.Bogus(3, 41);

        // Assert
        prizes.Select(p => p.Position).ShouldBe([1, 2, 3]);
        prizes.ShouldAllBe(p => p.Amount > 0);
    }
}
