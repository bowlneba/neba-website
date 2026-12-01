using System.Security.Claims;

using Bunit;
using Bunit.TestDoubles;

using ErrorOr;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Management;
using Neba.Website.Server.Help;
using Neba.Website.Server.Management;

namespace Neba.Website.Tests.Management;

[UnitTest]
[Component("Website.Management.ManagementHome")]
public sealed class ManagementHomeTests : IDisposable
{
    private static readonly ManagementModule People = ManagementModuleFactory.Create(
        name: "People", route: "/management/people", permission: Permissions.GetUsers);

    private static readonly ManagementModule Tax = ManagementModuleFactory.Create(
        name: "Tax", route: "/management/tax", permission: Permissions.ViewBackgroundJobsDashboard);

    private readonly BunitContext _ctx = new();
    private readonly BunitAuthorizationContext _auth;

    public ManagementHomeTests()
    {
        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _auth = _ctx.AddAuthorization();
        _ctx.Services.AddSingleton(new ManagementModuleCatalog([People, Tax]));
        _ctx.Services.AddSingleton(new WaitingWorkLoader(new FakeTimeProvider(), NullLogger<WaitingWorkLoader>.Instance));
        _ctx.Services.AddSingleton<HelpDocumentService>();
    }

    public void Dispose() => _ctx.Dispose();

    private IRenderedComponent<ManagementHome> Render(IEnumerable<IWaitingWorkSource> sources, params Permissions[] permissions)
    {
        _auth.SetAuthorized("staff@example.com");
        _auth.SetClaims([.. permissions.Select(permission => new Claim(Permissions.ClaimType, permission.Value))]);

        foreach (var source in sources)
        {
            _ctx.Services.AddSingleton(source);
        }

        return _ctx.Render<ManagementHome>();
    }

    [Fact(DisplayName = "Should ask only the modules the person may open")]
    public void Render_ShouldAskPermittedModulesOnly_WhenPersonLacksSome()
    {
        // Arrange
        var asked = new List<string>();
        IWaitingWorkSource Source(ManagementModule module) => WaitingWorkGroupFactory.CreateSource(module, answer: _ =>
        {
            asked.Add(module.Name);
            return Task.FromResult<ErrorOr<IReadOnlyCollection<WaitingWork>>>(new[] { WaitingWorkFactory.Create() });
        });

        // Act
        var cut = Render([Source(People), Source(Tax)], Permissions.GetUsers);

        // Assert
        cut.WaitForAssertion(() => cut.FindAll("a.work-line").Count.ShouldBe(1));
        asked.ShouldBe(["People"]);
        cut.Markup.ShouldNotContain("Tax");
    }

    [Fact(DisplayName = "Should show one module's lines while another is still loading")]
    public void Render_ShouldShowLines_WhenAnotherModuleIsLoading()
    {
        // Arrange
        using var gate = new SemaphoreSlim(0);

        // Act
        var cut = Render(
            [WaitingWorkGroupFactory.CreateSource(People), WaitingWorkGroupFactory.CreateGatedSource(gate, Tax)],
            Permissions.GetUsers, Permissions.ViewBackgroundJobsDashboard);

        // Assert
        cut.WaitForAssertion(() =>
        {
            cut.FindAll("a.work-line").Count.ShouldBe(1);
            cut.FindAll("[role=status]").Count.ShouldBe(1);
        });
    }

    [Fact(DisplayName = "A failed module should not break the others, and Try again should recover it")]
    public async Task Retry_ShouldRecoverModule_WhenItFailedBefore()
    {
        // Arrange
        var fail = true;
        var flaky = WaitingWorkGroupFactory.CreateSource(Tax, answer: _ => fail
            ? throw new InvalidOperationException("boom")
            : Task.FromResult<ErrorOr<IReadOnlyCollection<WaitingWork>>>(new[] { WaitingWorkFactory.Create() }));
        var cut = Render(
            [WaitingWorkGroupFactory.CreateSource(People), flaky], Permissions.GetUsers, Permissions.ViewBackgroundJobsDashboard);
        await cut.WaitForAssertionAsync(() => cut.Markup.ShouldContain("Could not check Tax"));
        var linesWhileFailed = cut.FindAll("a.work-line").Count;

        // Act
        fail = false;
        await cut.Find(".work-failed button").ClickAsync(new());

        // Assert
        linesWhileFailed.ShouldBe(1);
        await cut.WaitForAssertionAsync(() => cut.FindAll("a.work-line").Count.ShouldBe(2));
        cut.Markup.ShouldNotContain("Could not check");
    }

    [Fact(DisplayName = "Should say nothing is waiting when every module is clear")]
    public void Render_ShouldSayNothingIsWaiting_WhenEveryModuleIsClear()
    {
        // Arrange
        var sources = new[] { WaitingWorkGroupFactory.CreateSource(People, lines: []) };

        // Act
        var cut = Render(sources, Permissions.GetUsers);

        // Assert
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Nothing is waiting"));
    }

    [Fact(DisplayName = "Should say what Home is for, and offer its help page")]
    public void Render_ShouldShowHeader_WhenOpened()
    {
        // Arrange
        // Act
        var cut = Render([], Permissions.GetUsers);

        // Assert
        cut.Find("h1").TextContent.ShouldBe("Home");
        cut.Find("p").TextContent.ShouldBe("Work waiting for you");
        cut.FindAll("button[aria-label=Help]").Count.ShouldBe(1);
    }

    [Fact(DisplayName = "Should ask one module at a time, so sources that share a context never overlap")]
    public async Task Render_ShouldAskOneAtATime_WhenSourcesShareAContext()
    {
        // Arrange
        var context = new SharedContext();
        var sources = new[]
        {
            WaitingWorkGroupFactory.CreateSource(People, answer: _ => context.CountAsync()),
            WaitingWorkGroupFactory.CreateSource(Tax, answer: _ => context.CountAsync()),
        };

        // Act
        var cut = Render(sources, Permissions.GetUsers, Permissions.ViewBackgroundJobsDashboard);

        // Assert
        await cut.WaitForAssertionAsync(() => cut.FindAll("a.work-line").Count.ShouldBe(2));
        cut.Markup.ShouldNotContain("Could not check");
    }

    /// <summary>Like a database context: a second operation that starts while one runs throws.</summary>
    private sealed class SharedContext
    {
        private int _busy;

        public async Task<ErrorOr<IReadOnlyCollection<WaitingWork>>> CountAsync()
        {
            if (Interlocked.CompareExchange(ref _busy, 1, 0) != 0)
            {
                throw new InvalidOperationException("A second operation was started on this context.");
            }

            try
            {
                await Task.Yield();

                return new[] { WaitingWorkFactory.Create() };
            }
            finally
            {
                Interlocked.Exchange(ref _busy, 0);
            }
        }
    }

    [Fact(DisplayName = "Should stop asking when the person leaves the page")]
    public async Task Dispose_ShouldCancelCounts_WhenPersonLeaves()
    {
        // Arrange
        var token = CancellationToken.None;
        Render(
            [WaitingWorkGroupFactory.CreateSource(People, answer: async given =>
            {
                token = given;
                await Task.Delay(Timeout.InfiniteTimeSpan, given);
                return Array.Empty<WaitingWork>();
            })],
            Permissions.GetUsers);

        // Act
        await _ctx.DisposeComponentsAsync();

        // Assert
        token.IsCancellationRequested.ShouldBeTrue();
    }

    [Fact(DisplayName = "Should not fault or ask the next module when the person leaves during a count")]
    public async Task Dispose_ShouldStopQuietly_WhenModulesRemain()
    {
        // Arrange
        var askedNext = false;
        Render(
            [
                WaitingWorkGroupFactory.CreateSource(People, answer: async given =>
                {
                    await Task.Delay(Timeout.InfiniteTimeSpan, given);
                    return Array.Empty<WaitingWork>();
                }),
                WaitingWorkGroupFactory.CreateSource(Tax, answer: _ =>
                {
                    askedNext = true;
                    return Task.FromResult<ErrorOr<IReadOnlyCollection<WaitingWork>>>(Array.Empty<WaitingWork>());
                }),
            ],
            Permissions.GetUsers, Permissions.ViewBackgroundJobsDashboard);

        // Act
        await _ctx.DisposeComponentsAsync();
        var faulted = _ctx.Renderer.UnhandledException.IsCompleted;

        // Assert
        faulted.ShouldBeFalse();
        askedNext.ShouldBeFalse();
    }

    [Fact(DisplayName = "Try again should wait its turn while another module is still being asked")]
    public async Task Retry_ShouldWaitItsTurn_WhenAnotherModuleIsLoading()
    {
        // Arrange
        using var gate = new SemaphoreSlim(0);
        var peopleAsks = 0;
        var people = WaitingWorkGroupFactory.CreateSource(People, answer: _ => ++peopleAsks == 1
            ? throw new InvalidOperationException("boom")
            : Task.FromResult<ErrorOr<IReadOnlyCollection<WaitingWork>>>(new[] { WaitingWorkFactory.Create() }));
        var cut = Render(
            [people, WaitingWorkGroupFactory.CreateGatedSource(gate, Tax)],
            Permissions.GetUsers, Permissions.ViewBackgroundJobsDashboard);
        await cut.WaitForAssertionAsync(() => cut.Markup.ShouldContain("Could not check People"));

        // Act
        var retry = cut.Find(".work-failed button").ClickAsync(new());
        var asksWhileOtherRuns = peopleAsks;
        gate.Release();
        await retry;

        // Assert
        asksWhileOtherRuns.ShouldBe(1);
        await cut.WaitForAssertionAsync(() => cut.FindAll("a.work-line").Count.ShouldBe(2));
    }
}
