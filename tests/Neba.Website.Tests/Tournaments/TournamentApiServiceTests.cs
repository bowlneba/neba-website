using ErrorOr;

using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Seasons;
using Neba.Api.Contracts.Seasons.ListSeasons;
using Neba.Api.Contracts.Seasons.ListTournamentsInSeason;
using Neba.Api.Contracts.Tournaments;
using Neba.Api.Contracts.Tournaments.ListChampions;
using Neba.Api.Contracts.Tournaments.ListEligibleBowlers;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Services;
using Neba.Website.Server.Tournaments;
using Neba.Website.Server.Tournaments.Schedule;
using Neba.Website.Tests.TestSupport;

using Refit;
using Refit.Testing;

namespace Neba.Website.Tests.Tournaments;

[UnitTest]
[Component("Website.Tournaments.TournamentApiService")]
public sealed class TournamentApiServiceTests
{
    private readonly Mock<ISeasonsApi> _mockSeasonsApi;
    private readonly Mock<ITournamentsApi> _mockTournamentsApi;
    private readonly TournamentApiService _service;

    public TournamentApiServiceTests()
    {
        _mockSeasonsApi = new Mock<ISeasonsApi>(MockBehavior.Strict);
        _mockTournamentsApi = new Mock<ITournamentsApi>(MockBehavior.Strict);

        var mockStopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        mockStopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        mockStopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        var executor = new ApiExecutor(mockStopwatch.Object, new StubNavigationManager(), NullLogger<ApiExecutor>.Instance);

        _service = new TournamentApiService(executor, _mockSeasonsApi.Object, _mockTournamentsApi.Object);
    }

    // ── GetChampionsDataAsync ─────────────────────────────────────────────

    [Fact(DisplayName = "GetChampionsDataAsync should return summaries and years when API succeeds")]
    public async Task GetChampionsDataAsync_ShouldReturnSummariesAndYears_WhenApiSucceeds()
    {
        // Arrange
        var champion = TournamentChampionResponseFactory.Create();
        SetupChampionsSuccess([champion]);

        // Act
        var result = await _service.GetChampionsDataAsync(TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.Summaries.ShouldNotBeNull();
        result.Value.Years.ShouldNotBeNull();
    }

    [Fact(DisplayName = "GetChampionsDataAsync should return empty collections when API returns no items")]
    public async Task GetChampionsDataAsync_ShouldReturnEmptyCollections_WhenApiReturnsNoItems()
    {
        // Arrange
        SetupChampionsSuccess([]);

        // Act
        var result = await _service.GetChampionsDataAsync(TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.Summaries.ShouldBeEmpty();
        result.Value.Years.ShouldBeEmpty();
    }

    [Fact(DisplayName = "GetChampionsDataAsync should return error when API fails")]
    public async Task GetChampionsDataAsync_ShouldReturnError_WhenApiFails()
    {
        // Arrange
        SetupChampionsFailure(System.Net.HttpStatusCode.InternalServerError);

        // Act
        var result = await _service.GetChampionsDataAsync(TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
    }

    // ── GetSeasonsAsync ───────────────────────────────────────────────────

    [Fact(DisplayName = "GetSeasonsAsync should return mapped season view models when API succeeds")]
    public async Task GetSeasonsAsync_ShouldReturnMappedSeasonViewModels_WhenApiSucceeds()
    {
        // Arrange
        var season = new SeasonResponse
        {
            Id = "01000000000000000000000001",
            Description = "2024-2025 Season",
            StartDate = new DateOnly(2024, 9, 1),
            EndDate = new DateOnly(2025, 6, 30),
        };
        SetupSeasonsSuccess([season]);

        // Act
        var result = await _service.GetSeasonsAsync(TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.ShouldHaveSingleItem();
        var vm = result.Value.Single();
        vm.Id.ShouldBe(season.Id);
        vm.Description.ShouldBe(season.Description);
        vm.StartDate.ShouldBe(season.StartDate);
        vm.EndDate.ShouldBe(season.EndDate);
    }

    [Fact(DisplayName = "GetSeasonsAsync should return empty list when API returns no seasons")]
    public async Task GetSeasonsAsync_ShouldReturnEmptyList_WhenApiReturnsNoSeasons()
    {
        // Arrange
        SetupSeasonsSuccess([]);

        // Act
        var result = await _service.GetSeasonsAsync(TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.ShouldBeEmpty();
    }

    [Fact(DisplayName = "GetSeasonsAsync should return error when API fails")]
    public async Task GetSeasonsAsync_ShouldReturnError_WhenApiFails()
    {
        // Arrange
        SetupSeasonsFailure(System.Net.HttpStatusCode.ServiceUnavailable);

        // Act
        var result = await _service.GetSeasonsAsync(TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
    }

    // ── GetTournamentsForSeasonAsync ──────────────────────────────────────

    [Fact(DisplayName = "GetTournamentsForSeasonAsync should return mapped tournament view models when API succeeds")]
    public async Task GetTournamentsForSeasonAsync_ShouldReturnMappedViewModels_WhenApiSucceeds()
    {
        // Arrange
        var season = new SeasonViewModel
        {
            Id = "01000000000000000000000001",
            Description = "2024-2025 Season",
            StartDate = new DateOnly(2024, 9, 1),
            EndDate = new DateOnly(2025, 6, 30),
        };

        var tournament = new SeasonTournamentResponse
        {
            SidePrizeFunds = [],
            Id = "01000000000000000000000002",
            Name = "NEBA Singles",
            StartDate = new DateOnly(2024, 11, 1),
            EndDate = new DateOnly(2024, 11, 1),
            TournamentType = "Singles",
            Status = "Completed",
            TitleEligible = true,
            StatsEligible = true,
        };
        SetupTournamentsInSeasonSuccess(season.Id, [tournament]);

        // Act
        var result = await _service.GetTournamentsForSeasonAsync(season, TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.ShouldHaveSingleItem();
        var vm = result.Value.Single();
        vm.Id.ShouldBe(tournament.Id);
        vm.Name.ShouldBe(tournament.Name);
        vm.TournamentType.ShouldBe(tournament.TournamentType);
        vm.Status.ShouldBe(tournament.Status);
        vm.TitleEligible.ShouldBeTrue();
    }

    [Fact(DisplayName = "GetTournamentsForSeasonAsync should map side prize funds")]
    public async Task GetTournamentsForSeasonAsync_ShouldMapSidePrizeFunds()
    {
        // Arrange
        var season = new SeasonViewModel
        {
            Id = "01000000000000000000000001",
            Description = "2026-2027 Season",
            StartDate = new DateOnly(2026, 9, 1),
            EndDate = new DateOnly(2027, 6, 30),
        };
        var tournament = new SeasonTournamentResponse
        {
            SidePrizeFunds = [SeasonTournamentSidePrizeFundResponseFactory.Create()],
            Id = "01000000000000000000000002",
            Name = "NEBA Singles",
            StartDate = new DateOnly(2026, 11, 1),
            EndDate = new DateOnly(2026, 11, 1),
            TournamentType = "Singles",
            Status = "Scheduled",
            TitleEligible = false,
            StatsEligible = true,
        };
        SetupTournamentsInSeasonSuccess(season.Id, [tournament]);

        // Act
        var result = await _service.GetTournamentsForSeasonAsync(season, TestContext.Current.CancellationToken);

        // Assert
        var fund = result.Value.Single().SidePrizeFunds.ShouldHaveSingleItem();
        fund.Name.ShouldBe("Youth Prize Fund");
        fund.Total.ShouldBe(600m);
        fund.SponsorNames.ShouldBe(["Acme Lanes"]);
    }

    [Fact(DisplayName = "GetTournamentsForSeasonAsync should map team size and defending champions")]
    public async Task GetTournamentsForSeasonAsync_ShouldMapTeamSizeAndDefendingChampions()
    {
        // Arrange
        var season = new SeasonViewModel
        {
            Id = "01000000000000000000000001",
            Description = "2026-2027 Season",
            StartDate = new DateOnly(2026, 9, 1),
            EndDate = new DateOnly(2027, 6, 30),
        };

        var tournament = new SeasonTournamentResponse
        {
            SidePrizeFunds = [],
            Id = "01000000000000000000000002",
            Name = "NEBA Doubles",
            StartDate = new DateOnly(2027, 3, 1),
            EndDate = new DateOnly(2027, 3, 2),
            TournamentType = "Doubles",
            Status = "Scheduled",
            TitleEligible = false,
            StatsEligible = true,
            TeamSize = 2,
            DefendingChampions =
            [
                DefendingTeamResponseFactory.Create(sourceTruncated: true),
                DefendingTeamResponseFactory.Create(tournamentName: "Older Open", undefended: true)
            ],
        };
        SetupTournamentsInSeasonSuccess(season.Id, [tournament]);

        // Act
        var result = await _service.GetTournamentsForSeasonAsync(season, TestContext.Current.CancellationToken);

        // Assert
        var mapped = result.Value.Single();
        mapped.TeamSize.ShouldBe(2);
        mapped.DefendingChampions.Count.ShouldBe(2);
        mapped.DefendingChampions[0].SourceTruncated.ShouldBeTrue();
        mapped.DefendingChampions[0].Champions.ShouldBe(["Dave Smith", "Dana Jones"]);
        mapped.DefendingChampions[1].Undefended.ShouldBeTrue();
        mapped.ShowTeamEligibilityLink.ShouldBeTrue();
    }

    [Fact(DisplayName = "GetTournamentsForSeasonAsync should map the consecutive titles of each defending team and the next tournament id")]
    public async Task GetTournamentsForSeasonAsync_ShouldMapConsecutiveTitlesAndNextTournamentId()
    {
        // Arrange
        var season = new SeasonViewModel
        {
            Id = "01000000000000000000000001",
            Description = "2026-2027 Season",
            StartDate = new DateOnly(2026, 9, 1),
            EndDate = new DateOnly(2027, 6, 30),
        };

        var tournament = new SeasonTournamentResponse
        {
            SidePrizeFunds = [],
            Id = "01000000000000000000000002",
            Name = "NEBA Doubles",
            StartDate = new DateOnly(2027, 3, 1),
            EndDate = new DateOnly(2027, 3, 2),
            TournamentType = "Doubles",
            Status = "Scheduled",
            TitleEligible = false,
            StatsEligible = true,
            TeamSize = 2,
            NextTournamentId = "01000000000000000000000003",
            DefendingChampions = [DefendingTeamResponseFactory.Create(consecutiveTitles: 3)],
        };
        SetupTournamentsInSeasonSuccess(season.Id, [tournament]);

        // Act
        var result = await _service.GetTournamentsForSeasonAsync(season, TestContext.Current.CancellationToken);

        // Assert
        var mapped = result.Value.Single();
        mapped.NextTournamentId.ShouldBe("01000000000000000000000003");
        mapped.DefendingChampions.ShouldHaveSingleItem().ConsecutiveTitles.ShouldBe(3);
    }

    [Fact(DisplayName = "GetTournamentsForSeasonAsync should map TitleEligible true for a Scheduled tournament regardless of the API's raw flag")]
    public async Task GetTournamentsForSeasonAsync_ShouldMapTitleEligibleTrue_ForScheduledTournament()
    {
        // Arrange — a Scheduled tournament hasn't run yet, so the API's TitleEligible flag is
        // still false (it only turns true at completion); the mapping should correct for this
        // rather than showing a normal, not-yet-run tournament as "not eligible."
        var season = new SeasonViewModel
        {
            Id = "01000000000000000000000001",
            Description = "2024-2025 Season",
            StartDate = new DateOnly(2024, 9, 1),
            EndDate = new DateOnly(2025, 6, 30),
        };

        var tournament = new SeasonTournamentResponse
        {
            SidePrizeFunds = [],
            Id = "01000000000000000000000002",
            Name = "NEBA Singles",
            StartDate = new DateOnly(2025, 3, 1),
            EndDate = new DateOnly(2025, 3, 1),
            TournamentType = "Singles",
            Status = "Scheduled",
            TitleEligible = false,
            StatsEligible = true,
        };
        SetupTournamentsInSeasonSuccess(season.Id, [tournament]);

        // Act
        var result = await _service.GetTournamentsForSeasonAsync(season, TestContext.Current.CancellationToken);

        // Assert
        result.Value.Single().TitleEligible.ShouldBeTrue();
    }

    [Theory(DisplayName = "GetTournamentsForSeasonAsync should pass through the API's TitleEligible flag for finalized statuses")]
    [InlineData("Completed", true)]
    [InlineData("Completed", false)]
    [InlineData("Truncated", false)]
    [InlineData("Cancelled", false)]
    public async Task GetTournamentsForSeasonAsync_ShouldPassThroughTitleEligible_ForFinalizedStatuses(string status, bool titleEligible)
    {
        // Arrange
        var season = new SeasonViewModel
        {
            Id = "01000000000000000000000001",
            Description = "2024-2025 Season",
            StartDate = new DateOnly(2024, 9, 1),
            EndDate = new DateOnly(2025, 6, 30),
        };

        var tournament = new SeasonTournamentResponse
        {
            SidePrizeFunds = [],
            Id = "01000000000000000000000002",
            Name = "NEBA Singles",
            StartDate = new DateOnly(2024, 11, 1),
            EndDate = new DateOnly(2024, 11, 1),
            TournamentType = "Singles",
            Status = status,
            TitleEligible = titleEligible,
            StatsEligible = true,
        };
        SetupTournamentsInSeasonSuccess(season.Id, [tournament]);

        // Act
        var result = await _service.GetTournamentsForSeasonAsync(season, TestContext.Current.CancellationToken);

        // Assert
        result.Value.Single().TitleEligible.ShouldBe(titleEligible);
    }

    [Fact(DisplayName = "GetTournamentsForSeasonAsync should return empty list when season has no tournaments")]
    public async Task GetTournamentsForSeasonAsync_ShouldReturnEmptyList_WhenSeasonHasNoTournaments()
    {
        // Arrange
        var season = new SeasonViewModel
        {
            Id = "01000000000000000000000001",
            Description = "2024-2025 Season",
            StartDate = new DateOnly(2024, 9, 1),
            EndDate = new DateOnly(2025, 6, 30),
        };
        SetupTournamentsInSeasonSuccess(season.Id, []);

        // Act
        var result = await _service.GetTournamentsForSeasonAsync(season, TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.ShouldBeEmpty();
    }

    [Fact(DisplayName = "GetTournamentsForSeasonAsync should return error when API fails")]
    public async Task GetTournamentsForSeasonAsync_ShouldReturnError_WhenApiFails()
    {
        // Arrange
        var season = new SeasonViewModel
        {
            Id = "01000000000000000000000001",
            Description = "2024-2025 Season",
            StartDate = new DateOnly(2024, 9, 1),
            EndDate = new DateOnly(2025, 6, 30),
        };
        SetupTournamentsInSeasonFailure(season.Id, System.Net.HttpStatusCode.NotFound);

        // Act
        var result = await _service.GetTournamentsForSeasonAsync(season, TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
    }

    [Fact(DisplayName = "GetTournamentsForSeasonAsync should pass season label to mapped view model")]
    public async Task GetTournamentsForSeasonAsync_ShouldPassSeasonLabelToViewModel()
    {
        // Arrange — single-year season so label is just the year
        var season = new SeasonViewModel
        {
            Id = "01000000000000000000000001",
            Description = "2025 Season",
            StartDate = new DateOnly(2025, 1, 1),
            EndDate = new DateOnly(2025, 12, 31),
        };

        var tournament = new SeasonTournamentResponse
        {
            SidePrizeFunds = [],
            Id = "01000000000000000000000002",
            Name = "Singles Classic",
            StartDate = new DateOnly(2025, 3, 1),
            EndDate = new DateOnly(2025, 3, 1),
            TournamentType = "Singles",
            Status = "Scheduled",
            TitleEligible = false,
            StatsEligible = true,
        };
        SetupTournamentsInSeasonSuccess(season.Id, [tournament]);

        // Act
        var result = await _service.GetTournamentsForSeasonAsync(season, TestContext.Current.CancellationToken);

        // Assert
        result.Value.Single().Season.ShouldBe("2025");
    }

    // ── GetUpcomingTournamentsAsync ───────────────────────────────────────

    [Fact(DisplayName = "GetUpcomingTournamentsAsync should map each tournament and label it with the season its start date falls in")]
    public async Task GetUpcomingTournamentsAsync_ShouldLabelEachTournamentWithItsSeason()
    {
        // Arrange
        var seasons = new[]
        {
            new SeasonViewModel { Id = "01000000000000000000000001", Description = "2026 Season", StartDate = new DateOnly(2026, 1, 1), EndDate = new DateOnly(2026, 12, 31) },
            new SeasonViewModel { Id = "01000000000000000000000002", Description = "2027 Season", StartDate = new DateOnly(2027, 1, 1), EndDate = new DateOnly(2027, 12, 31) },
        };
        SetupUpcomingSuccess(
        [
            new SeasonTournamentResponse { SidePrizeFunds = [], Id = "t1", Name = "December Singles", StartDate = new DateOnly(2026, 12, 12), EndDate = new DateOnly(2026, 12, 12), TournamentType = "Singles", Status = "Scheduled", TitleEligible = false, StatsEligible = true },
            new SeasonTournamentResponse { SidePrizeFunds = [], Id = "t2", Name = "January Doubles", StartDate = new DateOnly(2027, 1, 16), EndDate = new DateOnly(2027, 1, 17), TournamentType = "Doubles", Status = "Scheduled", TitleEligible = false, StatsEligible = true },
        ]);

        // Act
        var result = await _service.GetUpcomingTournamentsAsync(seasons, TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.Select(t => (t.Name, t.Season)).ShouldBe([("December Singles", "2026"), ("January Doubles", "2027")]);
        result.Value.ShouldAllBe(t => t.TitleEligible);
    }

    [Fact(DisplayName = "GetUpcomingTournamentsAsync should label a tournament with its start year when no season contains it")]
    public async Task GetUpcomingTournamentsAsync_ShouldFallBackToStartYear_WhenNoSeasonContainsTournament()
    {
        // Arrange
        SetupUpcomingSuccess(
        [
            new SeasonTournamentResponse { SidePrizeFunds = [], Id = "t1", Name = "Orphan", StartDate = new DateOnly(2028, 3, 4), EndDate = new DateOnly(2028, 3, 4), TournamentType = "Singles", Status = "Scheduled", TitleEligible = false, StatsEligible = true },
        ]);

        // Act
        var result = await _service.GetUpcomingTournamentsAsync([], TestContext.Current.CancellationToken);

        // Assert
        result.Value.ShouldHaveSingleItem().Season.ShouldBe("2028");
    }

    [Fact(DisplayName = "GetUpcomingTournamentsAsync should return an empty list when nothing is upcoming")]
    public async Task GetUpcomingTournamentsAsync_ShouldReturnEmptyList_WhenNothingIsUpcoming()
    {
        // Arrange
        SetupUpcomingSuccess([]);

        // Act
        var result = await _service.GetUpcomingTournamentsAsync([], TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.ShouldBeEmpty();
    }

    [Fact(DisplayName = "GetUpcomingTournamentsAsync should return error when API fails")]
    public async Task GetUpcomingTournamentsAsync_ShouldReturnError_WhenApiFails()
    {
        // Arrange
        using var response = new StubApiResponse<CollectionResponse<SeasonTournamentResponse>>
        {
            IsSuccessStatusCode = false,
            StatusCode = System.Net.HttpStatusCode.InternalServerError,
            Content = (CollectionResponse<SeasonTournamentResponse>?)null
        };
        _mockTournamentsApi
            .Setup(x => x.ListUpcomingTournamentsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        // Act
        var result = await _service.GetUpcomingTournamentsAsync([], TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
    }

    // ── Helpers ───────────────────────────────────────────────────────────

    private void SetupChampionsSuccess(IReadOnlyCollection<TournamentChampionResponse> items)
    {
        using var response = new StubApiResponse<CollectionResponse<TournamentChampionResponse>>
        {
            IsSuccessStatusCode = true,
            StatusCode = System.Net.HttpStatusCode.OK,
            Content = new CollectionResponse<TournamentChampionResponse> { Items = items }
        };

        _mockTournamentsApi
            .Setup(x => x.ListTournamentChampionsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
    }

    private void SetupChampionsFailure(System.Net.HttpStatusCode statusCode)
    {
        using var response = new StubApiResponse<CollectionResponse<TournamentChampionResponse>>
        {
            IsSuccessStatusCode = false,
            StatusCode = statusCode,
            Content = (CollectionResponse<TournamentChampionResponse>?)null
        };

        _mockTournamentsApi
            .Setup(x => x.ListTournamentChampionsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
    }

    private void SetupSeasonsSuccess(IReadOnlyCollection<SeasonResponse> items)
    {
        using var response = new StubApiResponse<CollectionResponse<SeasonResponse>>
        {
            IsSuccessStatusCode = true,
            StatusCode = System.Net.HttpStatusCode.OK,
            Content = new CollectionResponse<SeasonResponse> { Items = items }
        };

        _mockSeasonsApi
            .Setup(x => x.ListSeasonsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
    }

    private void SetupSeasonsFailure(System.Net.HttpStatusCode statusCode)
    {
        using var response = new StubApiResponse<CollectionResponse<SeasonResponse>>
        {
            IsSuccessStatusCode = false,
            StatusCode = statusCode,
            Content = (CollectionResponse<SeasonResponse>?)null
        };

        _mockSeasonsApi
            .Setup(x => x.ListSeasonsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
    }

    private void SetupUpcomingSuccess(IReadOnlyCollection<SeasonTournamentResponse> items)
    {
        using var response = new StubApiResponse<CollectionResponse<SeasonTournamentResponse>>
        {
            IsSuccessStatusCode = true,
            StatusCode = System.Net.HttpStatusCode.OK,
            Content = new CollectionResponse<SeasonTournamentResponse> { Items = items }
        };

        _mockTournamentsApi
            .Setup(x => x.ListUpcomingTournamentsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
    }

    private void SetupTournamentsInSeasonSuccess(string seasonId, IReadOnlyCollection<SeasonTournamentResponse> items)
    {
        using var response = new StubApiResponse<CollectionResponse<SeasonTournamentResponse>>
        {
            IsSuccessStatusCode = true,
            StatusCode = System.Net.HttpStatusCode.OK,
            Content = new CollectionResponse<SeasonTournamentResponse> { Items = items }
        };

        _mockSeasonsApi
            .Setup(x => x.ListTournamentsInSeasonAsync(seasonId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
    }

    private void SetupTournamentsInSeasonFailure(string seasonId, System.Net.HttpStatusCode statusCode)
    {
        using var response = new StubApiResponse<CollectionResponse<SeasonTournamentResponse>>
        {
            IsSuccessStatusCode = false,
            StatusCode = statusCode,
            Content = (CollectionResponse<SeasonTournamentResponse>?)null
        };

        _mockSeasonsApi
            .Setup(x => x.ListTournamentsInSeasonAsync(seasonId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
    }

    [Fact(DisplayName = "GetEligibleBowlersAsync should return the mapped list when API succeeds")]
    public async Task GetEligibleBowlersAsync_ShouldReturnMappedList_WhenApiSucceeds()
    {
        // Arrange
        SetupEligibleBowlers(EligibleBowlersResponseFactory.Create());

        // Act
        var result = await _service.GetEligibleBowlersAsync(EligibleTournamentId, TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.ListApplies.ShouldBeTrue();
        result.Value.Bowlers.ShouldHaveSingleItem().Name.ShouldBe(EligibleBowlerSummaryResponseFactory.ValidName);
    }

    [Fact(DisplayName = "GetEligibleBowlersAsync should report no list when requirements are null")]
    public async Task GetEligibleBowlersAsync_ShouldNotApply_WhenRequirementsAreNull()
    {
        // Arrange
        SetupEligibleBowlers(EligibleBowlersResponseFactory.CreateNotApplicable());

        // Act
        var result = await _service.GetEligibleBowlersAsync(EligibleTournamentId, TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.ListApplies.ShouldBeFalse();
    }

    [Theory(DisplayName = "GetEligibleBowlersAsync should pass the API error through")]
    [InlineData(System.Net.HttpStatusCode.NotFound, ErrorType.NotFound, TestDisplayName = "Not found")]
    [InlineData(System.Net.HttpStatusCode.InternalServerError, ErrorType.Failure, TestDisplayName = "Server error")]
    public async Task GetEligibleBowlersAsync_ShouldReturnError_WhenApiFails(System.Net.HttpStatusCode status, ErrorType expected)
    {
        // Arrange
        SetupEligibleBowlers(null, status);

        // Act
        var result = await _service.GetEligibleBowlersAsync(EligibleTournamentId, TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Type.ShouldBe(expected);
    }

    private const string EligibleTournamentId = "01J7ZK8X6ZQJ8V3F8N9T9C9R2E";

    private void SetupEligibleBowlers(
        EligibleBowlersResponse? content,
        System.Net.HttpStatusCode status = System.Net.HttpStatusCode.OK)
    {
        using var response = new StubApiResponse<EligibleBowlersResponse>
        {
            IsSuccessStatusCode = status == System.Net.HttpStatusCode.OK,
            StatusCode = status,
            Content = content
        };

        _mockTournamentsApi
            .Setup(x => x.ListEligibleBowlersAsync(EligibleTournamentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
    }
}