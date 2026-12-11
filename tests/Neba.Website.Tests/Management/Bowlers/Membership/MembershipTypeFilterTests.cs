using Bunit;

using Neba.Api.Contracts.Memberships;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Management.Bowlers.Membership;

namespace Neba.Website.Tests.Management.Bowlers.Membership;

[UnitTest]
[Component("Memberships")]
public sealed class MembershipTypeFilterTests : IDisposable
{
    private readonly BunitContext _ctx = new();

    public void Dispose() => _ctx.Dispose();

    [Fact(DisplayName = "Should tick all six yearly types by default")]
    public void Render_ShouldTickEveryType_ByDefault()
    {
        // Arrange

        // Act
        var cut = _ctx.Render<MembershipTypeFilter>(p => p.Add(x => x.Excluded, []).Add(x => x.OnChange, _ => { }));

        // Assert
        var boxes = cut.FindAll("input[type=checkbox]");
        boxes.Count.ShouldBe(6);
        boxes.ShouldAllBe(box => box.HasAttribute("checked"));
    }

    [Fact(DisplayName = "Unticking a type should report its code with those already off")]
    public void Change_ShouldReportExcludedCodes()
    {
        // Arrange
        IReadOnlyCollection<string>? reported = null;
        var cut = _ctx.Render<MembershipTypeFilter>(p => p
            .Add(x => x.Excluded, [MembershipType.Courtesy.Value])
            .Add(x => x.OnChange, excluded => reported = excluded));

        // Act
        cut.FindAll("input[type=checkbox]")[0].Change(false);

        // Assert
        reported.ShouldBe([MembershipType.New.Value, MembershipType.Courtesy.Value]);
    }

    [Fact(DisplayName = "Ticking a type again should drop its code")]
    public void Change_ShouldDropCode_WhenTickedAgain()
    {
        // Arrange
        IReadOnlyCollection<string>? reported = null;
        var cut = _ctx.Render<MembershipTypeFilter>(p => p
            .Add(x => x.Excluded, [MembershipType.New.Value])
            .Add(x => x.OnChange, excluded => reported = excluded));

        // Act
        cut.FindAll("input[type=checkbox]")[0].Change(true);

        // Assert
        reported.ShouldNotBeNull().ShouldBeEmpty();
    }
}
