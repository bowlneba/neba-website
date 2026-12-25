using Neba.Api.Features.Fines;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;

namespace Neba.Api.Tests.Features.Fines;

[UnitTest]
[Component("Fines")]
public sealed class BowlerFineMappingTests
{
    [Theory(DisplayName = "ToResponse should give squad times in Eastern time")]
    [InlineData(1, -5, TestDisplayName = "Winter")]
    [InlineData(7, -4, TestDisplayName = "Summer")]
    public void ToResponse_ShouldUseEasternTime(int month, int offsetHours)
    {
        // Arrange
        var startsAt = new DateTimeOffset(2027, month, 9, 14, 0, 0, TimeSpan.Zero);
        var fine = BowlerFineDtoFactory.Create(givenSquadStartsAt: startsAt, paidSquadStartsAt: startsAt);

        // Act
        var response = fine.ToResponse();

        // Assert
        response.GivenSquadStartsAt.ShouldNotBeNull().Offset.ShouldBe(TimeSpan.FromHours(offsetHours));
        response.GivenSquadStartsAt.ShouldBe(startsAt);
        response.PaidSquadStartsAt.ShouldNotBeNull().Offset.ShouldBe(TimeSpan.FromHours(offsetHours));
    }
}