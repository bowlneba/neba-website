using ErrorOr;

using FastEndpoints;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Series.GetSeriesAdvancement;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Series;

namespace Neba.Api.Tests.Features.Series.GetSeriesAdvancement;

[UnitTest]
[Component("Series")]
public sealed class GetSeriesAdvancementEndpointTests
{
    private const string ValidId = "01000000000000000000000001";

    private static Mock<IQueryHandler<GetSeriesAdvancementQuery, ErrorOr<SeriesAdvancementDto>>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a GET route at /series/{id}/advancement that needs the CanViewSeriesAdvancement policy")]
    public void Configure_ShouldRegisterPermissionProtectedGetRoute()
    {
        // Arrange

        // Act
        var endpoint = Factory.Create<GetSeriesAdvancementEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("GET");
        endpoint.Definition.Routes.ShouldContain("/series/{id}/advancement");
        endpoint.Definition.PreBuiltUserPolicies!.ShouldContain("CanViewSeriesAdvancement");
        endpoint.Definition.PreBuiltUserPolicies!.Count.ShouldBe(1);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should return OK with the advancement mapped")]
    public async Task HandleAsync_ShouldReturnOkWithMappedAdvancement()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var dto = SeriesAdvancementDtoFactory.Bogus(1, 101).Single() with
        {
            PointsList = AdvancementPointsListDtoFactory.Create() with
            {
                TournamentId = new TournamentId("01000000000000000000000031"),
                TournamentName = "Points Open",
                TournamentEndDate = new DateOnly(2025, 6, 28),
                IsChosenTournament = false,
                Status = "Computed",
                IsStale = false,
                AsOf = new DateOnly(2025, 6, 28),
                VacancyCount = 1,
                CanMakeOfficial = true,
                Entries = [PointsListEntryDtoFactory.Create(new BowlerId("01000000000000000000000032"), "Pat Point", 412)],
                Overrides = [],
            },
        };
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<GetSeriesAdvancementQuery>(), ct)).ReturnsAsync(dto);
        var endpoint = Factory.Create<GetSeriesAdvancementEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(new GetSeriesAdvancementRequest { SeriesId = ValidId }, ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(200);
        await Verify(endpoint.Response);
    }

    [Fact(DisplayName = "HandleAsync should send the Series id from the route in the query")]
    public async Task HandleAsync_ShouldMapSeriesIdToQuery()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        GetSeriesAdvancementQuery? captured = null;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<GetSeriesAdvancementQuery>(), ct))
            .Callback<GetSeriesAdvancementQuery, CancellationToken>((q, _) => captured = q)
            .ReturnsAsync(SeriesAdvancementDtoFactory.Create());
        var endpoint = Factory.Create<GetSeriesAdvancementEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(new GetSeriesAdvancementRequest { SeriesId = ValidId }, ct);

        // Assert
        captured.ShouldNotBeNull();
        captured.SeriesId.ShouldBe(new SeriesId(ValidId));
    }

    [Fact(DisplayName = "HandleAsync should map every DTO field to the response, with ids as ULID strings")]
    public async Task HandleAsync_ShouldMapEveryField()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var stageId = SeriesStageId.New();
        var entry = FieldEntryDtoFactory.Create(bowlerName: "Entry Name", sourceStageId: stageId, place: 3, viaOverride: true);
        var listBowler = BowlerId.New();
        var overrideId = PointsListOverrideId.New();
        var pointsTournament = TournamentId.New();
        var pointsList = AdvancementPointsListDtoFactory.Create() with
        {
            TournamentId = pointsTournament,
            TournamentName = "Points Open",
            TournamentEndDate = new DateOnly(2025, 6, 28),
            IsChosenTournament = true,
            Status = "Official",
            IsStale = true,
            Problem = "The points tournament is cancelled.",
            AsOf = new DateOnly(2025, 6, 28),
            VacancyCount = 3,
            ComputedAt = new DateTimeOffset(2025, 6, 29, 1, 0, 0, TimeSpan.Zero),
            OfficialAt = new DateTimeOffset(2025, 6, 29, 2, 0, 0, TimeSpan.Zero),
            CanMakeOfficial = true,
            Entries = [PointsListEntryDtoFactory.Create(listBowler, "List Name", 412)],
            Overrides =
            [
                new PointsListOverrideDto(
                    overrideId, listBowler, "List Name", "Add", 412, "Printed list.", "admin-2",
                    new DateTimeOffset(2025, 6, 29, 3, 0, 0, TimeSpan.Zero), true),
            ],
        };
        var alreadyAdvanced = AlreadyAdvancedDtoFactory.Create(bowlerName: "Earlier Name", place: 5, earlierStageOrder: 1);
        var stageOverride = StageOverrideDtoFactory.Create(
            bowlerName: "Override Name", kind: "Clear", reason: "Moved.", createdBy: "admin-1",
            createdAt: new DateTimeOffset(2025, 4, 1, 8, 0, 0, TimeSpan.Zero), applied: false);
        var outcome = SurvivorOutcomeDtoFactory.Create(bowlerName: "Outcome Name", blockTotal: 1234, advanced: false);
        var position = SeriesPositionDtoFactory.Create(
            bowlerName: "Position Name", position: 4, bowled: false, isFinalist: true, canBeChosen: false);
        var squadId = SquadId.New();
        var stage = StageAdvancementDtoFactory.Create(
            stageId: stageId, order: 2, kind: "Survivor", status: "Official", isStale: true, needsSquad: true,
            computedAt: new DateTimeOffset(2025, 3, 1, 12, 0, 0, TimeSpan.Zero),
            canMakeOfficial: true,
            officialAt: new DateTimeOffset(2025, 3, 3, 12, 0, 0, TimeSpan.Zero),
            slotCount: 9, vacantSlotCount: 2, tournamentStatus: "Truncated", resolvedSquadId: squadId,
            entries: [entry], overrides: [stageOverride], survivorOutcomes: [outcome]) with
        {
            AlreadyAdvanced = [alreadyAdvanced],
        };
        var dto = SeriesAdvancementDtoFactory.Create(
            version: 7, targetField: 11, stages: [stage], positions: [position], pointsList: pointsList);
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<GetSeriesAdvancementQuery>(), ct)).ReturnsAsync(dto);
        var endpoint = Factory.Create<GetSeriesAdvancementEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(new GetSeriesAdvancementRequest { SeriesId = ValidId }, ct);

        // Assert
        var response = endpoint.Response;
        response.Version.ShouldBe(7);
        var advancedRow = response.Stages.Single().AlreadyAdvanced.Single();
        advancedRow.BowlerId.ShouldBe(alreadyAdvanced.BowlerId.Value.ToString());
        advancedRow.BowlerName.ShouldBe("Earlier Name");
        advancedRow.Place.ShouldBe(5);
        advancedRow.EarlierStageId.ShouldBe(alreadyAdvanced.EarlierStageId.Value.ToString());
        advancedRow.EarlierStageOrder.ShouldBe(1);
        response.TargetField.ShouldBe(11);

        var list = response.PointsList.ShouldNotBeNull();
        list.TournamentId.ShouldBe(pointsTournament.Value.ToString());
        list.TournamentName.ShouldBe("Points Open");
        list.TournamentEndDate.ShouldBe(new DateOnly(2025, 6, 28));
        list.IsChosenTournament.ShouldBeTrue();
        list.Status.ShouldBe("Official");
        list.IsStale.ShouldBeTrue();
        list.Problem.ShouldBe("The points tournament is cancelled.");
        list.AsOf.ShouldBe(new DateOnly(2025, 6, 28));
        list.VacancyCount.ShouldBe(3);
        list.ComputedAt.ShouldBe(pointsList.ComputedAt);
        list.OfficialAt.ShouldBe(pointsList.OfficialAt);
        list.CanMakeOfficial.ShouldBeTrue();
        var listEntry = list.Entries.Single();
        listEntry.BowlerId.ShouldBe(listBowler.Value.ToString());
        listEntry.BowlerName.ShouldBe("List Name");
        listEntry.Points.ShouldBe(412);
        var pick = list.Overrides.Single();
        pick.OverrideId.ShouldBe(overrideId.Value.ToString());
        pick.BowlerId.ShouldBe(listBowler.Value.ToString());
        pick.BowlerName.ShouldBe("List Name");
        pick.Kind.ShouldBe("Add");
        pick.Points.ShouldBe(412);
        pick.Reason.ShouldBe("Printed list.");
        pick.CreatedBy.ShouldBe("admin-2");
        pick.CreatedAt.ShouldBe(new DateTimeOffset(2025, 6, 29, 3, 0, 0, TimeSpan.Zero));
        pick.Applied.ShouldBeTrue();

        var mappedStage = response.Stages.Single();
        mappedStage.StageId.ShouldBe(stageId.Value.ToString());
        mappedStage.Order.ShouldBe(2);
        mappedStage.Kind.ShouldBe("Survivor");
        mappedStage.Status.ShouldBe("Official");
        mappedStage.IsStale.ShouldBeTrue();
        mappedStage.NeedsSquad.ShouldBeTrue();
        mappedStage.ComputedAt.ShouldBe(new DateTimeOffset(2025, 3, 1, 12, 0, 0, TimeSpan.Zero));
        mappedStage.CanMakeOfficial.ShouldBeTrue();
        mappedStage.OfficialAt.ShouldBe(new DateTimeOffset(2025, 3, 3, 12, 0, 0, TimeSpan.Zero));
        mappedStage.SlotCount.ShouldBe(9);
        mappedStage.VacantSlotCount.ShouldBe(2);
        mappedStage.TournamentId.ShouldBe(stage.TournamentId.Value.ToString());
        mappedStage.TournamentStatus.ShouldBe("Truncated");
        mappedStage.ResolvedSquadId.ShouldBe(squadId.Value.ToString());

        var mappedEntry = mappedStage.Entries.Single();
        mappedEntry.BowlerId.ShouldBe(entry.BowlerId.Value.ToString());
        mappedEntry.BowlerName.ShouldBe("Entry Name");
        mappedEntry.SourceStageId.ShouldBe(stageId.Value.ToString());
        mappedEntry.Place.ShouldBe(3);
        mappedEntry.ViaOverride.ShouldBeTrue();

        var mappedOverride = mappedStage.Overrides.Single();
        mappedOverride.OverrideId.ShouldBe(stageOverride.OverrideId.Value.ToString());
        mappedOverride.BowlerId.ShouldBe(stageOverride.BowlerId.Value.ToString());
        mappedOverride.BowlerName.ShouldBe("Override Name");
        mappedOverride.Kind.ShouldBe("Clear");
        mappedOverride.Reason.ShouldBe("Moved.");
        mappedOverride.CreatedBy.ShouldBe("admin-1");
        mappedOverride.CreatedAt.ShouldBe(new DateTimeOffset(2025, 4, 1, 8, 0, 0, TimeSpan.Zero));
        mappedOverride.Applied.ShouldBeFalse();

        var mappedOutcome = mappedStage.SurvivorOutcomes.Single();
        mappedOutcome.BowlerId.ShouldBe(outcome.BowlerId.Value.ToString());
        mappedOutcome.BowlerName.ShouldBe("Outcome Name");
        mappedOutcome.BlockTotal.ShouldBe(1234);
        mappedOutcome.Advanced.ShouldBeFalse();

        var mappedPosition = response.Positions.Single();
        mappedPosition.CanBeChosen.ShouldBeFalse();
        mappedPosition.BowlerId.ShouldBe(position.BowlerId.Value.ToString());
        mappedPosition.BowlerName.ShouldBe("Position Name");
        mappedPosition.Position.ShouldBe(4);
        mappedPosition.Bowled.ShouldBeFalse();
        mappedPosition.IsFinalist.ShouldBe(true);
    }

    [Fact(DisplayName = "HandleAsync should map null optional values to null and keep empty lists")]
    public async Task HandleAsync_ShouldMapNullOptionalValuesToNull()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var dto = SeriesAdvancementDtoFactory.Create(stages: [StageAdvancementDtoFactory.Create()]);
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<GetSeriesAdvancementQuery>(), ct)).ReturnsAsync(dto);
        var endpoint = Factory.Create<GetSeriesAdvancementEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(new GetSeriesAdvancementRequest { SeriesId = ValidId }, ct);

        // Assert
        endpoint.Response.PointsList.ShouldBeNull();
        endpoint.Response.Positions.ShouldBeEmpty();
        var stage = endpoint.Response.Stages.Single();
        stage.ComputedAt.ShouldBeNull();
        stage.CanMakeOfficial.ShouldBeFalse();
        stage.OfficialAt.ShouldBeNull();
        stage.SlotCount.ShouldBeNull();
        stage.VacantSlotCount.ShouldBeNull();
        stage.ResolvedSquadId.ShouldBeNull();
        stage.Entries.ShouldBeEmpty();
        stage.Overrides.ShouldBeEmpty();
        stage.SurvivorOutcomes.ShouldBeEmpty();
    }

    [Fact(DisplayName = "HandleAsync should return 404 when the Series does not exist")]
    public async Task HandleAsync_ShouldReturn404_WhenSeriesDoesNotExist()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<GetSeriesAdvancementQuery>(), ct)).ReturnsAsync(SeriesErrors.NotFound(new SeriesId(ValidId)));
        var endpoint = Factory.Create<GetSeriesAdvancementEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(new GetSeriesAdvancementRequest { SeriesId = ValidId }, ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(404);
    }

    [Fact(DisplayName = "HandleAsync should map the payout fields of each position and the Finale's state")]
    public async Task HandleAsync_ShouldMapPayoutsAndFinale()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var officialAt = new DateTimeOffset(2025, 9, 27, 20, 0, 0, TimeSpan.Zero);
        var dto = SeriesAdvancementDtoFactory.Create(
            positions:
            [
                SeriesPositionDtoFactory.Create(
                    position: 4, isFinalist: true, computedPosition: 5, finalePosition: 2,
                    settledBy: PayoutStep.Finale, prizeAmount: 500m, paidAmount: 475m),
            ],
            finale: AdvancementFinaleDtoFactory.Create(6, officialAt, canReplace: false, canEnterOrder: true, canMarkOfficial: false));
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<GetSeriesAdvancementQuery>(), ct)).ReturnsAsync(dto);
        var endpoint = Factory.Create<GetSeriesAdvancementEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(new GetSeriesAdvancementRequest { SeriesId = ValidId }, ct);

        // Assert
        var position = endpoint.Response.Positions.Single();
        position.ComputedPosition.ShouldBe(5);
        position.FinalePosition.ShouldBe(2);
        position.SettledBy.ShouldBe("Finale");
        position.PrizeAmount.ShouldBe(500m);
        position.PaidAmount.ShouldBe(475m);
        var finale = endpoint.Response.Finale!;
        finale.FinalistCount.ShouldBe(6);
        finale.OfficialAt.ShouldBe(officialAt);
        finale.CanReplace.ShouldBeFalse();
        finale.CanEnterOrder.ShouldBeTrue();
        finale.CanMarkOfficial.ShouldBeFalse();
    }

    [Fact(DisplayName = "HandleAsync should send no Finale for a Series with none")]
    public async Task HandleAsync_ShouldSendNoFinale()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<GetSeriesAdvancementQuery>(), ct)).ReturnsAsync(SeriesAdvancementDtoFactory.Create());
        var endpoint = Factory.Create<GetSeriesAdvancementEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(new GetSeriesAdvancementRequest { SeriesId = ValidId }, ct);

        // Assert
        endpoint.Response.Finale.ShouldBeNull();
    }
}