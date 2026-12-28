# Tournament Portal: squad scores (#368)

Staff open any squad of a tournament in the Tournament Portal, see its scores and squad cut line, and print them as a PDF. The page is read only: scores still come from the management software.

## Decisions locked in during scoping

Decided with the product owner on 2026-12-27.

**Not high-stakes.** The feature reads data only, so there is no separate performance or security target.

**Scope**

- The page shows the same tournament types as the public page (`TournamentType.ShowsSquadScores`): Singles, Non-Champions, Senior, Women, Senior / Women. A Cancelled tournament shows none. Settles the ticket's Q3.
- Bowlers with no scores are handled as on the public page (#311): a paid bowler with none is in the did-not-finish group. Settles Q4.
- Side cut letters show, as on the public page. It still does not mark who made a side cut. *Supersedes* the ticket note "No side cut marks".
- The page ignores the site switch that hides squad scores from the public.
- No chart, and no "last received" time (Q7, Q10). Charts get their own ticket, for both the public and staff sides.
- No live update, and nothing built for it (Q9). Entry transport (Q11) is settled with score entry.
- The management software needs no change.

**Access**

- New permission `Scores.View`, held by Admin, Webmaster, Tournament Director and Manager. No score helper role yet. Settles Q1.

**Highlights** (the public page's rules, on screen and in print)

- Squad high for each game: green fill. A 300: gold fill in its place.
- A full block (games 1-3, 4-6) of 800 or more: on screen, the public page's blue bar under its three games; **on the printed sheet, a dark green fill** on the three. A 300 stays gold.
- No highlight legend, on the page or the sheet.

**Screen flow**

1. Sidebar: **Scores** under Competition, beside Lane Assignments, with the same squad picker. The squad stays selected between the two pages.
2. For one squad: a read-only note; entries, spots, how many advance and the cut score; finished bowlers with each game, total, +/-, side cut letter and the cut line; did-not-finish bowlers in their own group.
3. **Print score sheet** opens, in a new tab, a PDF of the squad with the tournament's name and logo, made with QuestPDF (ADR-0012).

**Print guide.** The product owner's end-of-day Google Sheet: title is the tournament name; subtitle is squad, center and date; columns are Pos, Lane, Name, side cut, +/-, Game 1 to 5, Total; a heavy rule under the last advancer. The ticket leaves lanes off. Pos shows. The printed score sheet differs from the Google Sheet: no lanes, no text over the side cut column, the NEBA logo on the right and the tournament logo on the left (NEBA on the left when there is no tournament logo).

**Defaults taken while drafting** (2026-12-27, the product owner can change any)

- On a phone a bowler's games open two to a line, not in one line as the mockup draws them. Told to the product owner and accepted.
- `neba-data-table` gets dark mode row colors for every table that uses it, since this page cannot be read in dark mode without them.
- A squad where nobody has every game yet says so, on screen and in print, and keeps the running order.
- The printed summary with no tie reads "93 entries, 5 spots, cut at 1100". An earlier advancer prints as "Advanced Sat 9 AM".
- The issue's Q12, Q13 and Q14 are settled by the mockups. Q6 (the Masters) is out of scope here, and Q11 waits for score entry.

**For score entry, not built now** (product owner's idea)

- **Official and unofficial:** the printed sheet, not the staff page, gets an "Unofficial" mark under its title (a red boxed word). Nothing shows now, with no score entry. The likely switch is squad completion, as Tournament Director has it: unofficial until staff complete the squad.

- Entry is its own screen, reached by an "Enter scores" link from this page, not boxes on it: this list is sorted by score, and people entering scores work by lane pair. Tournament Director does the same: a read-only Scores tab with the link, then `/scores/entry/{game}/{lane}` with a board of pairs and one box per bowler, with Did not finish there too.

- A bowler's later games show as soon as they are entered, while rank and totals count only the games everyone still bowling has finished.
- A did-not-finish flag separates a bowler still being waited on from one who will not finish.
- Tournament Director does this already (`countedGames` in `api/src/features/results/fullGame.ts` of `bowlingmegabucks/tournament-director`): uncounted games show dimmed with a dagger.
- Lane assignments per game wait for score entry too.

- **The sidebar name.** **Scores** is right for now. When score entry arrives, rethink it: this read-only page is the standings (it may be renamed **Standings**), and the new link is for score capture. Decide the name, the address and the permission name then.

## Implementing this plan

**Read first, in this order:** this section; "Decisions locked in during scoping" (its "Screen flow" is the agreed flow); "Commit plan"; then only the sections the current commit needs, from the map below. Do not read the whole file: it is about 1,500 lines.

**When two parts disagree:** decisions first, then the notes under each phase ("Check while building"), then the code drafts, then issue #368 and the docs. Where a name in the plan does not match the repo, the repo wins; fix the plan.

**State of the drafts.** No code here has been compiled or run. Where a comment says "as today" or "as LaneAssignmentsPage's", copy from the file named. Assumed and not checked:

| Assumption | Shows up in commit |
| --- | --- |
| QuestPDF 2026.9.2 draws with its own font | 8 locally; in the Linux API container only after a staging deploy |
| The QuestPDF layout calls (`BorderBottom`, `AlignBottom`, `ColumnSpan`, `Height`) exist as written; look them up with Context7 | 9 |
| The `Send.BytesAsync` and `Produces<byte[]>` signatures, and the PDF in the OpenAPI document | 10 |
| `AddRefitGeneratedClient` handles `IApiResponse<HttpContent>` | 10 |
| Phone cut and group rows span the table and do not react to a tap | 13 |

**For each commit:**

1. Read its entry in the commit plan and its sections.
2. Make the changes in this session.
3. Build, then run only that area's tests once, showing failures rather than whole logs:
   - `dotnet build`
   - `dotnet test --project tests/Neba.Api.Tests --filter-class "*SquadScore*"` (change the pattern to suit)
   - `dotnet test --project tests/Neba.Website.Tests --filter-class "*Score*"`
   - `npx playwright test tests/e2e/PortalScores.spec.ts tests/e2e/SquadScores.spec.ts`
4. Fix failures. If the code drifted from the plan, fix the plan.
5. Stage that commit's files by name, commit with the subject and the trailer under "Commit plan", and tick both its boxes.

Run the full suite once, at the end.

**Do not:**

- spawn subagents (agents helped draft and review the plan, not build it);
- build score entry, the "Unofficial" mark, counted games, lanes per game, charts, a "last received" time or live updates;
- add a highlight legend, mark who made a side cut, or change the management software;
- add a database change or a migration;
- put personal data, security detail or how the management software is built into the repo's docs or mockups.

**Before specific commits:**

- Commit 8: ADR-0012 settles the QuestPDF Community license. No key or secret is needed.
- Commit 13: open the page in light, dark and phone width beside the mockup.

**Mockups:** `docs/plans/mockups/tournament-portal-squad-scores/`. `option-1.html` is the chosen screen (commit 13). `score-sheet.html` is the printed sheet (commits 8 and 9). `option-2.html` was set aside.

**Commit to section map**

| Commit | Sections |
| --- | --- |
| 1 | none |
| 2 | Phase 1: Domain, Tests |
| 3 | Phase 1: Shared within Tournaments, `ListSquadScores` (edit), Contracts (first bullet), Tests |
| 4 | Phase 2: Mapping, Tests |
| 5 | Phase 1: Security |
| 6 | Phase 1: `GetSquadScores`, Contracts; Phase 2: Docs (policy row) |
| 7 | Phase 1: Storage and images, Tests |
| 8 | Phase 1: Reports |
| 9 | Phase 1: `SquadScoreSheetDocument`, and the `SquadScoreSheetDto` record in `PrintSquadScores` |
| 10 | Phase 1: `PrintSquadScores`, Contracts, Tests |
| 11 | Phase 2: Score sheet address, Area (the policy constant), Tests |
| 12 | Phase 2: Dark phone rows |
| 13 | Phase 2: Area, Page, Table, Docs (help), Tests |
| 14 | Phase 2: Tests (Playwright and mock) |
| 15 | Phase 2: Docs (design guide, ubiquitous language) |
| 16 | none |

**Progress** (resume at the first unchecked box)

- [x] 1. Add the plan for squad scores in the Tournament Portal
- [x] 2. Work out squad score marks in the domain
- [x] 3. Share the squad standings reader and send the marks
- [x] 4. Take score marks from the API on the tournament page
- [x] 5. Add the permission to view scores
- [x] 6. Add the API for one squad's scores
- [x] 7. Read stored files as bytes and turn images into PNG
- [x] 8. Add the shared layout for printed reports
- [x] 9. Lay out the squad score sheet
- [x] 10. Add the API for the squad score sheet
- [x] 11. Show the score sheet in the browser
- [x] 12. Paint phone table rows for dark mode
- [x] 13. Add the Scores page to the Tournament Portal
- [x] 14. Test the Scores page in the browser
- [x] 15. Record the score page decisions
- [x] 16. Run dotnet format

## Phase 1: API

No database change and no migration. Paths are under `src/Neba.Api/` unless they start with another folder.

### Domain

`Features/Tournaments/Domain/SquadCuts/SquadScoreMarks.cs` (new):

```csharp
namespace Neba.Api.Features.Tournaments.Domain.SquadCuts;

/// <summary>What stands out in one bowler's row. Games are game numbers, starting at 1.</summary>
internal sealed record ScoreMarks(int? OverUnder, IReadOnlyList<int> HighGames, IReadOnlyList<int> BigBlockGames);

internal static class SquadScoreMarks
{
    private const int Par = 200;
    private const int BlockLength = 3;
    private const int BigBlock = 800;

    public static IReadOnlyDictionary<Ulid, ScoreMarks> For(SquadStandings squad)
    {
        ArgumentNullException.ThrowIfNull(squad);

        var all = squad.Finished.Concat(squad.DidNotFinish).ToList();

        // A bowler who did not finish can still have the squad's high game.
        var high = all.SelectMany(s => s.Games)
            .GroupBy(g => g.GameNumber)
            .ToDictionary(g => g.Key, g => g.Max(x => x.Score));

        return all.ToDictionary(s => s.CompetitorId, s => new ScoreMarks(
            s.Games.Count == 0 ? null : s.Total - (Par * s.Games.Count),
            [.. s.Games.Where(g => g.Score == high[g.GameNumber]).Select(g => g.GameNumber)],
            [
                // Games 1-3, 4-6 and so on: only a full block counts.
                .. s.Games.GroupBy(g => (g.GameNumber - 1) / BlockLength)
                    .Where(block => block.Count() == BlockLength && block.Sum(g => g.Score) >= BigBlock)
                    .SelectMany(block => block.Select(g => g.GameNumber))
            ]));
    }
}
```

A 300 stays a plain `score == 300` where it is drawn.

### Shared within Tournaments

`Features/Tournaments/SquadScoreRowDto.cs` (moved from `ListSquadScores/`, namespace `Neba.Api.Features.Tournaments`), with three new members:

```csharp
/// <summary>Pins over or under 200 a game; null with no scores.</summary>
public required int? OverUnder { get; init; }
/// <summary>Game numbers where this is the squad's high game.</summary>
public required IReadOnlyList<int> HighGames { get; init; }
/// <summary>Game numbers in a full block of 800 or more.</summary>
public required IReadOnlyList<int> BigBlockGames { get; init; }
```

`Features/Tournaments/SquadStandingsDto.cs` moves the same way, unchanged.

`Features/Tournaments/SquadStandingsReader.cs` (new). Its body is today's `ListSquadScoresQueryHandler`, moved, with these changes:

```csharp
internal sealed record SquadStandingsReading(
    bool ShowsScores,
    IReadOnlyCollection<SquadId> SquadIds,
    IReadOnlyList<SquadStandingsDto> Squads);

internal sealed class SquadStandingsReader(AppDbContext appDbContext)
{
    public async Task<ErrorOr<SquadStandingsReading>> ReadAsync(TournamentId id, CancellationToken cancellationToken)
    {
        // The tournament query, as today.
        if (tournament is null)
        {
            return TournamentErrors.TournamentNotFound(id);
        }

        var squads = tournament.Squads.OrderBy(s => s.BowlingDateTimeUtc).ToList();
        var squadIds = squads.ConvertAll(s => s.Id);

        if (tournament.Status == TournamentStatus.Cancelled || !tournament.TournamentType.ShowsSquadScores)
        {
            return new SquadStandingsReading(false, squadIds, []);
        }

        // Scores, paid registrations, side cuts, fields and the calculator, as today.

        return new SquadStandingsReading(true, squadIds,
            [.. standings.Select((squad, index) => ToDto(squad, squads[index].BowlingDateTimeUtc, bowlers, sideCuts))]);
    }

    // LoadSideCutsAsync, ToDto and Competitor move here. ToDto adds:
    //     var marks = SquadScoreMarks.For(squad);
    //     OverUnder = marks[standing.CompetitorId].OverUnder,
    //     HighGames = marks[standing.CompetitorId].HighGames,
    //     BigBlockGames = marks[standing.CompetitorId].BigBlockGames
}
```

`Features/Tournaments/SquadStandingsResponseMapping.cs` (new): `ToResponse()` for `SquadStandingsDto` and `SquadScoreRowDto`, moved from `ListSquadScoresEndpoint` and the handler's mapping there, plus the three new members. Both score endpoints use it.

`ApplicationConfiguration.cs`, beside the other readers:

```csharp
services.AddScoped<SquadStandingsReader>();
```

### `ListSquadScores` (edit)

```csharp
internal sealed class ListSquadScoresQueryHandler(SquadStandingsReader reader)
    : IQueryHandler<ListSquadScoresQuery, ErrorOr<SquadScoresDto>>
{
    public async Task<ErrorOr<SquadScoresDto>> HandleAsync(
        ListSquadScoresQuery query, CancellationToken cancellationToken)
    {
        var reading = await reader.ReadAsync(query.Id, cancellationToken);

        return reading.IsError
            ? reading.Errors
            : new SquadScoresDto { Squads = reading.Value.Squads };
    }
}
```

The endpoint's `OkAsync` becomes `Squads = [.. result.Value.Squads.Select(squad => squad.ToResponse())]`. Add the three members to the Summary example.

### `GetSquadScores` (new, `Features/Tournaments/GetSquadScores/`)

```csharp
internal sealed record GetSquadScoresQuery : IQuery<ErrorOr<GetSquadScoresDto>>
{
    public required TournamentId TournamentId { get; init; }
    public required SquadId SquadId { get; init; }
}

internal sealed record GetSquadScoresDto
{
    /// <summary>Null when the tournament shows no squad scores.</summary>
    public required SquadStandingsDto? Standings { get; init; }
}

internal sealed class GetSquadScoresQueryHandler(SquadStandingsReader reader)
    : IQueryHandler<GetSquadScoresQuery, ErrorOr<GetSquadScoresDto>>
{
    public async Task<ErrorOr<GetSquadScoresDto>> HandleAsync(
        GetSquadScoresQuery query, CancellationToken cancellationToken)
    {
        var reading = await reader.ReadAsync(query.TournamentId, cancellationToken);

        if (reading.IsError)
        {
            return reading.Errors;
        }

        if (!reading.Value.SquadIds.Contains(query.SquadId))
        {
            return TournamentErrors.SquadNotFound(query.SquadId);
        }

        return new GetSquadScoresDto
        {
            Standings = reading.Value.Squads.SingleOrDefault(s => s.SquadId == query.SquadId)
        };
    }
}

internal sealed class GetSquadScoresRequest
{
    [BindFrom("id")]
    public required string TournamentId { get; set; }

    [BindFrom("squadId")]
    public required string SquadId { get; set; }
}
```

`GetSquadScoresRequestValidator`: the two rule chains of `ListRegistrationsRequestValidator`, with error codes `GetSquadScoresRequest.*`.

`GetSquadScoresEndpoint`: the shape of `ListRegistrationsEndpoint`, with:

```csharp
Get("{id}/squads/{squadId}/scores");
Group<TournamentsEndpointGroup>();
Options(options => options.WithVersionSet("Tournaments").MapToApiVersion(new ApiVersion(1, 0)));
Policies(PermissionCatalog.ViewScores.PolicyName);
PreProcessor<NoStorePreProcessor<GetSquadScoresRequest>>();
Description(description => description
    .WithName("GetSquadScores")
    .WithTags("Admin")
    .Produces<GetSquadScoresResponse>(StatusCodes.Status200OK)
    .ProducesProblemDetails(StatusCodes.Status400BadRequest)
    .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
    .ProducesProblemDetails(StatusCodes.Status403Forbidden)
    .ProducesProblemDetails(StatusCodes.Status404NotFound)
    .ProducesProblemDetails(StatusCodes.Status500InternalServerError));

// Success:
await Send.OkAsync(new GetSquadScoresResponse { Standings = result.Value.Standings?.ToResponse() }, ct);
```

`GetSquadScoresSummary`: `Response<GetSquadScoresResponse>(200, ...)` with an example, and `ProblemDetails` for 400, 401, 403, 404.

### `PrintSquadScores` (new, `Features/Tournaments/PrintSquadScores/`)

```csharp
internal sealed record PrintSquadScoresQuery : IQuery<ErrorOr<SquadScoreSheetFileDto>>
{
    public required TournamentId TournamentId { get; init; }
    public required SquadId SquadId { get; init; }
}

internal sealed record SquadScoreSheetFileDto(byte[] Content, string FileName);

internal sealed record SquadScoreSheetDto
{
    public required string TournamentName { get; init; }
    public required string? BowlingCenterName { get; init; }
    /// <summary>PNG bytes; null prints the NEBA logo alone.</summary>
    public required byte[]? Logo { get; init; }
    public required DateTimeOffset PrintedAt { get; init; }
    public required SquadStandingsDto Standings { get; init; }
    /// <summary>Every squad's start, for "Advanced Sat 9 AM".</summary>
    public required IReadOnlyDictionary<SquadId, DateTimeOffset> SquadStarts { get; init; }
}
```

Handler:

```csharp
internal sealed class PrintSquadScoresQueryHandler(
    SquadStandingsReader reader,
    AppDbContext appDbContext,
    IFileStorageService fileStorageService,
    IImageResizer imageResizer,
    TimeProvider timeProvider,
    ILogger<PrintSquadScoresQueryHandler> logger)
    : IQueryHandler<PrintSquadScoresQuery, ErrorOr<SquadScoreSheetFileDto>>
{
    public async Task<ErrorOr<SquadScoreSheetFileDto>> HandleAsync(
        PrintSquadScoresQuery query, CancellationToken cancellationToken)
    {
        var reading = await reader.ReadAsync(query.TournamentId, cancellationToken);

        if (reading.IsError)
        {
            return reading.Errors;
        }

        if (!reading.Value.SquadIds.Contains(query.SquadId))
        {
            return TournamentErrors.SquadNotFound(query.SquadId);
        }

        var standings = reading.Value.Squads.SingleOrDefault(s => s.SquadId == query.SquadId);

        if (standings is null || standings.Finished.Count + standings.DidNotFinish.Count == 0)
        {
            return TournamentErrors.NoSquadScoresToPrint(query.SquadId);
        }

        var header = await appDbContext.Tournaments
            .AsNoTracking()
            // A past tournament's center may have closed since.
            .IgnoreQueryFilters([BowlingCenterConfiguration.QueryFilters.OpenCentersFilter])
            .Where(t => t.Id == query.TournamentId)
            .Select(t => new
            {
                t.Name,
                CenterName = t.BowlingCenter != null ? t.BowlingCenter.Name : null,
                LogoContainer = t.Logo != null ? t.Logo.Container : null,
                LogoPath = t.Logo != null ? t.Logo.Path : null,
                Sponsors = t.Sponsors.Select(s => new
                {
                    s.TitleSponsor,
                    Container = s.Sponsor.Logo != null ? s.Sponsor.Logo.Container : null,
                    Path = s.Sponsor.Logo != null ? s.Sponsor.Logo.Path : null
                }).ToList()
            })
            .SingleAsync(cancellationToken);

        var (container, path) = TournamentLogoResolver.Resolve(
            header.LogoContainer,
            header.LogoPath,
            header.Sponsors.Select(s => (s.TitleSponsor, s.Container, s.Path)));

        var sheet = new SquadScoreSheetDto
        {
            TournamentName = header.Name,
            BowlingCenterName = header.CenterName,
            Logo = await LoadLogoAsync(container, path, cancellationToken),
            PrintedAt = TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), EasternTimeZone.Instance),
            Standings = standings,
            SquadStarts = reading.Value.Squads.ToDictionary(s => s.SquadId, s => s.StartsAt)
        };

        var fileName = string.Create(CultureInfo.InvariantCulture, $"squad-scores-{standings.StartsAt:yyyy-MM-dd-HHmm}.pdf");

        return new SquadScoreSheetFileDto(SquadScoreSheetDocument.Generate(sheet), fileName);
    }

    // A missing or unreadable logo must not stop the sheet from printing.
    private async Task<byte[]?> LoadLogoAsync(string? container, string? path, CancellationToken cancellationToken)
    {
        if (container is null || path is null)
        {
            return null;
        }

        try
        {
            var stored = await fileStorageService.GetBytesAsync(container, path, cancellationToken);

            if (stored is null)
            {
                return null;
            }

            var png = await imageResizer.ToPngAsync(stored, cancellationToken);
            return png.IsError ? null : png.Value;
        }
        catch (RequestFailedException ex)
        {
            logger.LogScoreSheetLogoUnavailable(ex, container, path);
            return null;
        }
    }
}
```

In the same file as the handler:

```csharp
internal static partial class PrintSquadScoresLogMessages
{
    [LoggerMessage(Level = LogLevel.Warning,
        Message = "The score sheet printed without its logo: {Container}/{Path} could not be read.")]
    public static partial void LogScoreSheetLogoUnavailable(
        this ILogger<PrintSquadScoresQueryHandler> logger, Exception exception, string container, string path);
}
```

`TournamentErrors` (edit):

```csharp
public static Error NoSquadScoresToPrint(SquadId squadId)
    => Error.NotFound(
        code: "Tournament.Squad.NoScoresToPrint",
        description: $"Squad '{squadId}' has no scores to print.");
```

Endpoint (Request and Validator as `GetSquadScores`, codes `PrintSquadScoresRequest.*`):

```csharp
internal sealed class PrintSquadScoresEndpoint(
    IQueryHandler<PrintSquadScoresQuery, ErrorOr<SquadScoreSheetFileDto>> queryHandler)
    : Endpoint<PrintSquadScoresRequest>
{
    public override void Configure()
    {
        Get("{id}/squads/{squadId}/score-sheet");
        // Group, version, Policies(ViewScores) and NoStorePreProcessor as GetSquadScores.

        Description(description => description
            .WithName("PrintSquadScores")
            .WithTags("Admin")
            .Produces<byte[]>(StatusCodes.Status200OK, MediaTypeNames.Application.Pdf)
            // 400, 401, 403, 404, 500 as GetSquadScores
            );
    }

    public override async Task HandleAsync(PrintSquadScoresRequest req, CancellationToken ct)
    {
        // Errors as GetSquadScores.
        await Send.BytesAsync(
            result.Value.Content,
            fileName: result.Value.FileName,
            contentType: MediaTypeNames.Application.Pdf,
            cancellation: ct);
    }
}
```

`PrintSquadScoresSummary`: `Response<byte[]>(200, "The score sheet, a PDF.", contentType: MediaTypeNames.Application.Pdf)`.

### `SquadScoreSheetDocument`

`Features/Tournaments/PrintSquadScores/SquadScoreSheetDocument.cs` (new). US Letter, portrait, with a Pos column. `mockups/tournament-portal-squad-scores/score-sheet.html` is the look. No highlight key.

```csharp
internal static class SquadScoreSheetDocument
{
    private const int Perfect = 300;

    public static byte[] Generate(SquadScoreSheetDto sheet)
        => Build(sheet).GeneratePdf();

    internal static IDocument Build(SquadScoreSheetDto sheet)
    {
        var squad = sheet.Standings;
        var rows = squad.Finished.Concat(squad.DidNotFinish).ToList();
        var games = Math.Max(squad.GamesPerSquad ?? 0, rows.Max(r => r.Games.Count));
        var finished = squad.Finished.ToList();
        var cutAfter = squad.CutScore is null ? -1 : finished.FindLastIndex(r => r.Advances);

        return ReportDocument.Create(
            new ReportHeading(sheet.TournamentName, Subtitle(sheet), sheet.Logo, sheet.PrintedAt),
            content => content.Column(column =>
            {
                column.Item().AlignCenter().Text(text => Summary(text, squad));
                column.Item().PaddingTop(6).Table(table =>
                {
                    Columns(table, games);
                    table.Header(header => Heading(header, games));

                    var columns = (uint)(games + 5);

                    for (var i = 0; i < finished.Count; i++)
                    {
                        Row(table, finished[i], (i + 1).ToString(ReportDocument.Culture), games,
                            shaded: i % 2 == 1, sheet.SquadStarts);

                        // Its own row, so the line prints when the last finisher advances too.
                        if (i == cutAfter)
                        {
                            table.Cell().ColumnSpan(columns).Height(3).Background(Colors.Black);
                        }
                    }

                    if (squad.DidNotFinish.Count > 0)
                    {
                        table.Cell().ColumnSpan(columns).Height(22).BorderBottom(2).AlignBottom()
                            .Text("Did not finish").Bold();

                        foreach (var (row, i) in squad.DidNotFinish.Select((r, i) => (r, i)))
                        {
                            Row(table, row, string.Empty, games, shaded: i % 2 == 1, sheet.SquadStarts);
                        }
                    }
                });
            }));
    }
}
```

Private parts:

- `Subtitle`: `"Saturday 9 AM - {center} - January 9, 2027 - Scores"`, with minutes when the squad does not start on the hour, leaving out a missing center.
- `Summary`: one centered line, the numbers bold. The first of these that fits:
  - nobody has every game: "93 entries. Not every game is in yet."
  - no cut ratio: "93 entries"
  - ratio, no cut score: "93 entries, 5 spots"
  - a tie adds bowlers (`Advancing` over `Spots`): "93 entries, 5 spots, 7 advance because of a tie at 1100"
  - otherwise: "93 entries, 5 spots, cut at 1100"
- "Nobody has every game" is `squad.GamesPerSquad is { } g && finished.Count > 0 && finished.TrueForAll(r => r.Games.Count(x => x is not null) < g)`. The calculator then lists everyone as finished and sets no spots.
- `Columns`: Pos 28, Name relative, side cut 32, +/- 40, one 40 for each game, Total 44 (points).
- `Heading`: "Pos, Name, (no text), +/-, Game 1..n, Total", one line high, white on `#768892`, repeated on each page.
- `Row`: every cell has a 0.75 point `#555555` border, and a shaded row has a `#EEF1F2` fill; the side cut letters on the side cut's color; a dash for a game not bowled. An earlier advancer has "Advanced Sat 9 AM" beside the name, 8 points, `#444444`, from `SquadStarts[AdvancedInSquadId]` in the form `ddd h tt` (`ddd h:mm tt` off the hour).
- Game cell: background gold `#E0B454` with `#2B1D00` text when the score is 300, else `#C9E8D8` with `#0F3D28` when the game is in `HighGames`; when it is in `BigBlockGames` (and not 300), a `#5F9E7D` fill with white text, in place of the high game's.
- +/-: `+250` in `#136C34`, `−12` in `#B30709`, `E` for zero.

### Reports (first use of QuestPDF)

`Directory.Packages.props` and `Neba.Api.csproj`:

```xml
<PackageVersion Include="QuestPDF" Version="2026.9.2" />

<PackageReference Include="QuestPDF" />
<EmbeddedResource Include="Reports\Assets\neba-logo.png" />
```

`Reports/Assets/neba-logo.png`: a copy of `src/Neba.Website.Server/wwwroot/images/neba-logo.png`.

`Reports/ReportHeading.cs` and `Reports/ReportDocument.cs`:

```csharp
internal sealed record ReportHeading(string Title, string Subtitle, byte[]? Logo, DateTimeOffset PrintedAt);

internal static class ReportDocument
{
    public static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("en-US");

    private static readonly byte[] NebaLogo = LoadNebaLogo();

    private static byte[] LoadNebaLogo()
    {
        using var stream = typeof(ReportDocument).Assembly
            .GetManifestResourceStream("Neba.Api.Reports.Assets.neba-logo.png")
            ?? throw new InvalidOperationException("The NEBA logo is not in the assembly.");
        using var bytes = new MemoryStream();
        stream.CopyTo(bytes);
        return bytes.ToArray();
    }

    // Once per process, however the first report is made.
    static ReportDocument() => QuestPDF.Settings.License = LicenseType.Community;

    public static IDocument Create(ReportHeading heading, Action<IContainer> content)
        => Document.Create(document => document.Page(page =>
        {
            page.Size(PageSizes.Letter);
            page.Margin(36);
            page.DefaultTextStyle(x => x.FontSize(10));

            page.Header().PaddingBottom(8).Row(row =>
            {
                // The tournament logo on the left and NEBA on the right; NEBA alone goes on the left.
                row.ConstantItem(56).Height(56).AlignMiddle().AlignCenter().Image(heading.Logo ?? NebaLogo).FitArea();
                row.RelativeItem().AlignCenter().Column(column =>
                {
                    column.Item().AlignCenter().Text(heading.Title).FontSize(16).Bold();
                    column.Item().AlignCenter().Text(heading.Subtitle).FontSize(11).SemiBold();
                });
                var right = row.ConstantItem(56).Height(56);
                if (heading.Logo is not null)
                {
                    right.AlignMiddle().AlignCenter().Image(NebaLogo).FitArea();
                }
            });

            page.Content().Element(content);

            page.Footer().PaddingTop(6).Row(row =>
            {
                row.RelativeItem().Text($"Printed {heading.PrintedAt.ToString("MMM d, yyyy h:mm tt", Culture)}").FontSize(8);
                row.RelativeItem().AlignRight().Text(text =>
                {
                    text.DefaultTextStyle(x => x.FontSize(8));
                    text.Span("Page ");
                    text.CurrentPageNumber();
                    text.Span(" of ");
                    text.TotalPages();
                });
            });
        }));
}
```

The font is Lato, which QuestPDF ships and uses by default, so there is nothing to register and `UseSystemFonts` stays off.

`docs/adr/0012-questpdf-for-printed-reports.md` (edit; it exists as Proposed): status Accepted, and replace two lines of the Decision:

- "Set `QuestPDF.Settings.License = LicenseType.Community` once, before the first report is made."
- "Reports use Lato, which QuestPDF ships. The containers have no system fonts we can count on, so `UseSystemFonts` stays off."

### Storage and images

`Storage/IFileStorageService.cs` and `AzureBlobStorageService.cs`. `GetFileAsync` returns text, which would damage an image, so add:

```csharp
/// <summary>A file's bytes, or null when it does not exist.</summary>
Task<byte[]?> GetBytesAsync(string container, string path, CancellationToken cancellationToken);
```

Implemented as `GetFileAsync` is (activity, logs, metrics), returning `result.Value.Content.ToArray()`.

`Uploads/IImageResizer.cs` and `ImageSharpResizer.cs`. QuestPDF cannot draw a GIF, which the logo upload allows:

```csharp
/// <summary>Re-encodes a stored image as PNG.</summary>
Task<ErrorOr<byte[]>> ToPngAsync(byte[] content, CancellationToken cancellationToken);

// ImageSharpResizer
public async Task<ErrorOr<byte[]>> ToPngAsync(byte[] content, CancellationToken cancellationToken)
{
    try
    {
        using var source = new MemoryStream(content);
        using var image = await Image.LoadAsync(source, cancellationToken);
        using var png = new MemoryStream();
        await image.SaveAsPngAsync(png, cancellationToken);
        return png.ToArray();
    }
    catch (Exception ex) when (IsUnreadableImage(ex))
    {
        logger.LogImageIdentifyFailed(ex);
        return ImageErrors.Unreadable;
    }
}
```

### Security

`Neba.Api.Contracts/Security/Permission.cs`:

```csharp
/// <summary>
/// Permission to see and print squad scores in the Tournament Portal. Held by Admin, Webmaster, Manager and Tournament Director.
/// </summary>
public static readonly Permissions ViewScores = new("Scores.View", "View Scores");
```

`Security/Infrastructure/SecurityRoleSeeder.cs`: add `Permissions.ViewScores` after `Permissions.ViewRegistrations` in all three role lists.

### Contracts

- `Tournaments/ListSquadScores/SquadScoreRowResponse.cs`: add `int? OverUnder`, `required IReadOnlyList<int> HighGames`, `required IReadOnlyList<int> BigBlockGames`, each with XML docs and an example.
- `Tournaments/GetSquadScores/GetSquadScoresResponse.cs` (new):

```csharp
public sealed record GetSquadScoresResponse
{
    /// <summary>Null when the tournament shows no squad scores.</summary>
    public SquadStandingsResponse? Standings { get; init; }
}
```

- `Tournaments/ITournamentsApi.cs`:

```csharp
/// <summary>Gets one squad's scores and squad cut. For staff.</summary>
[Get("/tournaments/{tournamentId}/squads/{squadId}/scores")]
Task<IApiResponse<GetSquadScoresResponse>> GetSquadScoresAsync(
    string tournamentId, string squadId, CancellationToken cancellationToken = default);

/// <summary>Gets one squad's printable score sheet as a PDF. For staff.</summary>
[Get("/tournaments/{tournamentId}/squads/{squadId}/score-sheet")]
Task<IApiResponse<HttpContent>> GetSquadScoreSheetAsync(
    string tournamentId, string squadId, CancellationToken cancellationToken = default);
```

### Tests

| Test | Covers |
| --- | --- |
| `SquadScoreMarksTests` (unit) | +/- with and without scores; tied high game; high game held by a bowler who did not finish; block in games 1-3 but not 2-4; four games, only 1-3; block with a game missing |
| `SquadStandingsReaderTests` (integration) | today's `ListSquadScoresQueryHandlerTests` cases, moved; `ShowsScores` false for Cancelled and for a type that shows none; marks reach the rows |
| `ListSquadScores*` | handler cases reduced to mapping the reading; snapshot and exposure tests updated |
| `GetSquadScores*` | handler (unknown tournament, unknown squad, type that shows none, success), endpoint snapshot, validator, Summary, 401 and 403 |
| `PrintSquadScores*` | handler (nothing to print, missing logo, storage failure, success), endpoint, validator, Summary, 401 and 403 |
| `SquadScoreSheetDocumentTests` (unit) | bytes start `%PDF` with no logo, no cut and a did-not-finish group; 60 bowlers make two pages (`GenerateImages().Count()`); the cut line when every finisher advances; each summary line |
| `AzureBlobStorageService` (Testcontainers) | binary round trip through `GetBytesAsync`; missing file |
| `ImageSharpResizer` | GIF and WEBP come out as PNG; bad bytes give an error |

Factories: `SquadStandingsDtoFactory` and `SquadScoresDtoFactory` follow the moved DTOs; `SquadScoreRowDtoFactory` and `SquadScoreRowResponseFactory` gain the marks; new `GetSquadScoresResponseFactory`, `GetSquadScoresDtoFactory`, `SquadScoreSheetDtoFactory`. Any test that lists role permissions gains `Scores.View`.

The e2e mock (`tests/e2e/mock-api/mock-api-server.ts`) needs the three new row members in the same commit as the contract, with values that match each row's games (+/-, the high game of each squad, blocks of 800 or more). Empty values would drop the public page's highlights.

### Check while building

- That QuestPDF's default font works in the Linux API container with no system fonts.
- The `Send.BytesAsync` and `Produces<byte[]>` signatures against the installed FastEndpoints, and that the OpenAPI document shows the PDF response.
- That `AddRefitGeneratedClient` handles an `IApiResponse<HttpContent>` return.

## Phase 2: UI

Paths are under `src/Neba.Website.Server/` unless they start with another folder. No JavaScript file is added.

### Area

`Tournaments/Portal/TournamentAreas.cs`, after `LaneAssignments`:

```csharp
/// <summary>The value of <c>Permissions.ViewScores.PolicyName</c>, which an attribute cannot read.</summary>
public const string ScoresPolicy = "Permission:Scores.View";

public static readonly TournamentArea Scores = new()
{
    Name = "Scores",
    Group = TournamentAreaGroups.Competition,
    Path = "scores",
    IsPerSquad = true,
    HiddenForTeams = true,
    Icon = "scoreboard",
    Permission = Permissions.ViewScores
};
```

`Tournaments/Portal/TournamentAreaCatalog.cs`: add `TournamentAreas.Scores` after `TournamentAreas.LaneAssignments` in `Registered`. The sidebar, the portal policy, the lock on the page and the public page's "Open in Tournament Portal" link follow from this.

### Mapping

`Tournaments/Detail/Scores/SquadScoresMappingExtensions.cs` (edit). The public page and the staff page share it. The `BigBlock` constant and the high-game and block sums go: the API sends the marks.

```csharp
extension(SquadScoresResponse response)
{
    public SquadScoresViewModel ToViewModel()
    {
        var labels = response.Squads.ToDictionary(s => s.SquadId, s => Label(s.StartsAt.DateTime));
        return new([.. response.Squads.Select(squad => squad.ToSheet(labels))]);
    }
}

extension(SquadStandingsResponse squad)
{
    /// <param name="labels">
    /// Each squad's label by ID. It must cover the earlier squads a bowler advanced from.
    /// </param>
    public SquadSheetViewModel ToSheet(IReadOnlyDictionary<string, string> labels)
    {
        var all = squad.Finished.Concat(squad.DidNotFinish).ToList();
        var count = Math.Max(squad.GamesPerSquad ?? 0, all.Count == 0 ? 0 : all.Max(r => r.Games.Count));
        var finished = squad.Finished.ToList();

        return new()
        {
            Id = squad.SquadId,
            Label = labels.GetValueOrDefault(squad.SquadId) ?? Label(squad.StartsAt.DateTime),
            Summary = Summary(squad),
            CutScore = squad.CutScore,
            GameCount = count,
            Finished = [.. finished.Select(r => ToRow(r, count, labels))],
            DidNotFinish = [.. squad.DidNotFinish.Select(r => ToRow(r, count, labels))],
            CutAfter = squad.CutScore is null ? -1 : finished.FindLastIndex(r => r.Advances),
            // With nobody at every game, the API lists everyone as finished and sets no spots.
            IsPartlyImported = squad.GamesPerSquad is { } needed
                && finished.Count > 0
                && finished.TrueForAll(r => r.Games.Count(g => g is not null) < needed)
        };
    }
}

private static ScoreRowViewModel ToRow(
    SquadScoreRowResponse row, int count, IReadOnlyDictionary<string, string> labels)
{
    var games = Enumerable.Range(0, count)
        .Select(i => i < row.Games.Count ? row.Games[i] : null)
        .ToList();

    return new()
    {
        // BowlerName and Badge as today.
        OverUnder = row.OverUnder is { } difference ? FormatOverUnder(difference) : string.Empty,
        OverUnderCss = row.OverUnder >= 0 ? "scores__plus" : "scores__minus",
        Games = [.. games.Select((score, i) => new ScoreCellViewModel(
            score,
            row.HighGames.Contains(i + 1),
            score == Perfect,
            row.BigBlockGames.Contains(i + 1)))],
        Total = games.TrueForAll(g => g is null) ? null : row.Total,
        AdvancedOn = row.AdvancedInSquadId is { } id
            ? "Advanced on " + (labels.GetValueOrDefault(id) ?? "an earlier squad")
            : null
    };
}

// Was private and took a DateTimeOffset. The staff page has each squad's time on the center's clock.
internal static string Label(DateTime startsAt)
    => startsAt.ToString(startsAt.Minute == 0 ? "ddd h tt" : "ddd h:mm tt", DisplayCulture.English);
```

`Tournaments/Detail/Scores/SquadSheetViewModel.cs` (edit):

```csharp
/// <summary>Whether no bowler has every game yet, so there is no cut.</summary>
public bool IsPartlyImported { get; init; }
```

### Page

`Tournaments/Portal/Scores/ScoresPage.razor` (new):

```razor
@page "/tournaments/{Id}/portal/scores"
@page "/tournaments/{Id}/portal/squads/{SquadId}/scores"
@using Microsoft.AspNetCore.Authorization
@using Neba.Website.Server.Management
@attribute [Authorize(Policy = TournamentAreas.ScoresPolicy)]
@rendermode @(new InteractiveServerRenderMode(prerender: false))

<PageTitle>Scores - BowlNEBA</PageTitle>

<ManagementPageHeader Title="Scores" HelpDocName="tournament-scores">
    <Actions>
        @if (PrintHref is { } href)
        {
            <a class="neba-btn neba-btn-primary" href="@href" target="_blank" rel="noopener">
                <span class="material-symbols-outlined" aria-hidden="true">print</span> Print score sheet
                <span class="sr-only">, opens in a new tab</span>
            </a>
        }
    </Actions>
</ManagementPageHeader>

@if (_squads is { } squads && (_squad is not null || squads.Count > 1))
{
    <SquadPicker Squads="@squads" CurrentId="@_squad?.Id" HrefFor="@HrefFor" />
}

<DelayedSkeleton IsLoading="@IsLoading" Label="Loading scores">
    <Skeleton><NebaSkeletonLoader Type="SkeletonType.Text" Rows="8" /></Skeleton>
    <ChildContent>
        @if (_isRefused)
        {
            <NebaAlert Severity="NotifySeverity.Warning" Title="No Access" Dismissible="false"
                       Message="You no longer have access to these scores. Sign in again, or ask an admin." />
        }
        else if (_errorMessage is not null)
        {
            <NebaAlert Severity="NotifySeverity.Error" Title="Unable to Load" Message="@_errorMessage" Dismissible="false" />
            <button type="button" class="neba-btn neba-btn-secondary" @onclick="OpenAsync">Try again</button>
        }
        else if (_squads is { Count: 0 })
        {
            <p>This tournament has no squads yet.</p>
        }
        else if (_isUnknownSquad)
        {
            <p>That squad is not in this tournament. <a href="@TournamentAreas.Scores.Href(Id)">Go to the current squad</a></p>
        }
        else if (_isRead)
        {
            if (_sheet is null)
            {
                <p>@(_isCancelled
                    ? "This tournament was cancelled, so it has no scores."
                    : "This type of tournament has no squad scores.")</p>
            }
            else
            {
                <p class="note">Scores are entered in the management software. Reload this page to see a new import.</p>

                @if (!_sheet.HasScores)
                {
                    <p>No scores yet for this squad.</p>
                }
                else
                {
                    <p class="facts">
                        <span>@_sheet.Summary.Entries</span>
                        @if (_sheet.Summary.Spots is { } spots)
                        {
                            <span>@spots</span>
                        }
                        @if (_sheet.Summary.Advancing is { } advancing)
                        {
                            <span>@advancing (tie)</span>
                        }
                        @if (_sheet.CutScore is { } cut)
                        {
                            <span>Cut score @cut</span>
                        }
                    </p>
                    @if (_sheet.IsPartlyImported)
                    {
                        <p class="note">Not every game is in yet, so there is no cut line. Bowlers with more games are listed first, then by pins. These are not places yet.</p>
                    }
                    else if (_sheet.Summary.Spots is null)
                    {
                        <p class="note">This tournament has no cut ratio, so no cut line shows.</p>
                    }

                    <StaffScoreTable @key="_sheet.Id" Squad="@_sheet" />
                }
            }
        }
    </ChildContent>
</DelayedSkeleton>
```

`ScoresPage.razor.cs` (new). It follows `LaneAssignmentsPage` without the live updates:

```csharp
public sealed partial class ScoresPage : ComponentBase, IDisposable
{
    private const string CancelledStatus = "Cancelled";

    // Ends when the squad changes or the page closes, and with it every read.
    private CancellationTokenSource? _visit;
    private string? _openTournamentId;
    private string? _openSquadId;

    private IReadOnlyList<PortalSquad>? _squads;
    private string? _currentSquadId;
    private bool _isCancelled;

    private PortalSquad? _squad;
    private bool _isUnknownSquad;
    private bool _isRefused;
    private bool _isRead;
    private string? _errorMessage;
    private SquadSheetViewModel? _sheet;

    // [Inject]: ApiExecutor, ITournamentsApi, PortalTournamentLoader, NavigationManager, TimeProvider.
    // [Parameter]: Id, SquadId, as on LaneAssignmentsPage.

    private bool IsLoading
        => !_isRead && !_isRefused && !_isUnknownSquad && _errorMessage is null && _squads is not { Count: 0 };

    private string? PrintHref
        => _sheet is { HasScores: true } && _squad is not null ? ScoreSheetEndpoint.Href(Id, _squad.Id) : null;

    protected override Task OnParametersSetAsync()
        => Id == _openTournamentId && SquadId == _openSquadId ? Task.CompletedTask : OpenAsync();

    public void Dispose() => CancelVisit();

    private string HrefFor(string squadId) => TournamentAreas.Scores.Href(Id, squadId);

    private async Task OpenAsync()
    {
        var visit = StartVisit();

        // Read again with no squad in the address: the one that was current may since have been removed.
        if (_squads is null || SquadId is null)
        {
            var loaded = await LoadTournamentAsync(visit);

            if (loaded.IsError)
            {
                _errorMessage = loaded.FirstError.Description;
                return;
            }
        }

        if (SquadId is null)
        {
            if (_currentSquadId is not null)
            {
                GoToSquad(_currentSquadId);
            }

            return;
        }

        _squad = _squads!.FirstOrDefault(s => string.Equals(s.Id, SquadId, StringComparison.OrdinalIgnoreCase));
        _isUnknownSquad = _squad is null;

        if (_squad is not null)
        {
            await ReadAsync(visit);
        }
    }

    // GoToSquad: as LaneAssignmentsPage's, with TournamentAreas.Scores. It checks the path is still this page's.
    // StartVisit: cancels the last visit, forgets _squads when Id changes, and clears _squad, _isUnknownSquad,
    // _isRefused, _isRead, _errorMessage and _sheet.
    // LoadTournamentAsync: as LaneAssignmentsPage's, setting _isCancelled = tournament.Value.Status == CancelledStatus.

    private async Task ReadAsync(CancellationToken visit)
    {
        var squadId = _squad!.Id;
        var result = await ApiExecutor.ExecuteAsync(
            "TournamentsApi", "GetSquadScores", ct => TournamentsApi.GetSquadScoresAsync(Id, squadId, ct), visit);

        // The answer to an earlier visit must not show on this one.
        visit.ThrowIfCancellationRequested();

        if (result.IsError)
        {
            var error = result.FirstError;
            _isRefused = error.Type == ErrorType.Unauthorized || error.IsPermissionRefusal;
            _isUnknownSquad = error.Type == ErrorType.NotFound;

            if (!_isRefused && !_isUnknownSquad)
            {
                _errorMessage = error.Description;
            }

            return;
        }

        var labels = _squads!.ToDictionary(
            s => s.Id, s => SquadScoresMappingExtensions.Label(s.StartsAt), StringComparer.OrdinalIgnoreCase);

        _sheet = result.Value.Standings?.ToSheet(labels);
        _isRead = true;
    }
}
```

`ScoresPage.razor.css` (new):

```css
.note {
    margin: 0 0 0.75rem;
    color: var(--neba-text-muted);
    font-size: 0.875rem;
}

.facts {
    display: flex;
    flex-wrap: wrap;
    gap: 0.25rem 2rem;
    margin: 0 0 0.75rem;
    font-weight: 700;
}
```

### Table

`Tournaments/Portal/Scores/StaffScoreTable.razor` (new). It follows `mockups/tournament-portal-squad-scores/option-1.html` and uses the shared phone layout (`neba-data-table`): Pos, Name (with the side cut) and +/- show, and a tap opens the games and total, two to a line. This differs from the mockup's one line of games, on purpose: the product owner was told on 2026-12-27 and accepted it. Cells are all `td`, because `neba-data-table.js` counts them.

```razor
@using Neba.Website.Server.Tournaments.Detail.Scores

<div class="sheet">
    <table class="neba-data-table">
        <caption class="sr-only">@Squad.Label scores</caption>
        <thead>
            <tr>
                <th scope="col">Pos</th>
                <th scope="col" class="name">Name</th>
                <th scope="col">+/−</th>
                @for (var game = 1; game <= Squad.GameCount; game++)
                {
                    <th scope="col">Game @game</th>
                }
                <th scope="col">Total</th>
            </tr>
        </thead>
        <tbody>
            @for (var i = 0; i < Squad.Finished.Count; i++)
            {
                @Row(Squad.Finished[i], (i + 1).ToString(DisplayCulture.English))
                @if (i == Squad.CutAfter)
                {
                    <tr class="cut" @key="@("cut")"><td colspan="@Columns"><span>Cut @Squad.CutScore</span></td></tr>
                }
            }
            @if (Squad.DidNotFinish.Count > 0)
            {
                <tr class="group" @key="@("dnf")"><td colspan="@Columns">Did not finish</td></tr>
                @foreach (var row in Squad.DidNotFinish)
                {
                    @Row(row, string.Empty)
                }
            }
        </tbody>
    </table>
</div>

@code {
    [Parameter, EditorRequired]
    public SquadSheetViewModel Squad { get; set; } = default!;

    private int Columns => Squad.GameCount + 4;

    private static RenderFragment Row(ScoreRowViewModel row, string position) => @<tr @key="row">
        <td>@position</td>
        <td class="name">
            @row.BowlerName
            @if (row.Badge is { } badge)
            {
                <span class="sidecut" style="@("background:" + badge.Color)" title="@badge.Name">
                    <span aria-hidden="true">@badge.Abbreviation</span><span class="sr-only">@badge.Name</span>
                </span>
            }
            @if (row.AdvancedOn is not null)
            {
                <span class="advanced">@row.AdvancedOn</span>
            }
        </td>
        <td class="@row.OverUnderCss">@row.OverUnder</td>
        @foreach (var cell in row.Games)
        {
            <td class="game">
                <span class="@CellCss(cell)">
                    @if (cell.Score is null)
                    {
                        <span aria-hidden="true">–</span><span class="sr-only">no score</span>
                    }
                    else
                    {
                        @cell.Score
                    }
                    @if (cell.IsSquadHigh)
                    {
                        <span class="sr-only">, high game</span>
                    }
                    @if (cell.InBigBlock)
                    {
                        <span class="sr-only">, in a block of 800 or more</span>
                    }
                </span>
            </td>
        }
        <td class="total">@row.Total</td>
    </tr>;

    // A 300 takes its own color in place of the high game's.
    private static string CellCss(ScoreCellViewModel cell)
    {
        var high = cell.IsSquadHigh ? "scores__high" : string.Empty;
        var css = cell.IsPerfect ? "scores__perfect" : high;
        return cell.InBigBlock ? css + " scores__block" : css;
    }
}
```

`StaffScoreTable.razor.css` (new). The fills sit on a `span` inside the cell, because the phone layout clears every cell's own background.

```css
.sheet {
    --scores-high: #c9e8d8;
    --scores-high-text: #0f3d28;
    --scores-block: #3E4FD9;
    --scores-plus: #136c34;
    --scores-minus: #b30709;
    overflow-x: auto;
    background: var(--neba-bg-panel);
}

.dark .sheet {
    --scores-high: #1d4a36;
    --scores-high-text: #d5f5e4;
    --scores-block: #A5AEEB;
    --scores-plus: #6fd596;
    --scores-minus: #ff8f8f;
}

table { width: 100%; border-collapse: collapse; color: var(--neba-text); font-variant-numeric: tabular-nums; }

th {
    padding: 0.4rem 0.5rem;
    border-bottom: 2px solid var(--neba-border);
    color: var(--neba-text-muted);
    font-size: 0.8125rem;
    font-weight: 600;
    text-align: center;
    white-space: nowrap;
}

td { padding: 0.35rem 0.5rem; border-bottom: 1px solid var(--neba-border); text-align: center; white-space: nowrap; }

th.name, td.name { text-align: left; font-weight: 500; }
td.game { padding: 0.15rem; }
.game > span { display: block; padding: 0.2rem 0.35rem; }

.total { font-family: var(--neba-font-display); font-size: 1.05rem; font-weight: 800; }
.scores__plus { color: var(--scores-plus); font-weight: 600; }
.scores__minus { color: var(--scores-minus); font-weight: 600; }
.scores__high { background: var(--scores-high); color: var(--scores-high-text); font-weight: 700; }
.scores__perfect { background: var(--neba-gold); color: var(--neba-on-gold); font-weight: 800; }
.scores__block { box-shadow: inset 0 -3px 0 var(--scores-block); }

tr.cut td { padding: 0; border: 0; border-top: 4px solid var(--neba-text); text-align: left; }

.cut span {
    display: inline-block;
    padding: 0 0.5rem 0.1rem;
    border-radius: 0 0 4px 0;
    background: var(--neba-text);
    color: var(--neba-bg-panel);
    font-size: 0.75rem;
    font-weight: 700;
}

tr.group td { padding-top: 1.25rem; border-bottom: 2px solid var(--neba-border); font-weight: 700; text-align: left; }

/* .sidecut and .advanced: copy .scores__badge and .scores__advanced from SquadStandings.razor.css. */

/* neba-data-table's phone width. Its list display would shrink the two rows that span the table. */
@media (max-width: 767px) {
    tr.cut, tr.cut td, tr.group, tr.group td { display: block; }
    td.name { white-space: normal; }
}
```

### Dark phone rows

`wwwroot/neba-data-table.css` (edit). It paints phone rows light gray and has no dark rules, so dark mode text cannot be read on any table that uses it. Add, before the reduced motion block:

```css
.dark table.neba-data-table[data-compact] tbody tr[data-expandable] {
    background: var(--neba-bg-panel);
    border-bottom-color: var(--neba-border);
}

.dark table.neba-data-table[data-compact="expandable"] tbody tr[data-expandable][data-open] {
    background: var(--neba-surface-high);
}

.dark table.neba-data-table[data-compact] tbody tr[data-expandable] > td[data-secondary]::before {
    color: var(--neba-text-muted);
}
```

### Score sheet address

`Tournaments/Portal/Scores/ScoreSheetEndpoint.cs` (new). An address under `/portal` with its own endpoint and policy wins over the portal's refuse-everything catch-all. It does not use `ApiExecutor`, which moves the page on a 401 and there is no page here.

Every failure returns a body. A bare 403 or 404 under `/portal` would be swapped for the portal's no-access page.

```csharp
internal static class ScoreSheetEndpoint
{
    private const string Route = TournamentPortal.HomeRoute + "/squads/{squadId}/score-sheet";

    public static string Href(string tournamentId, string squadId)
        => $"{TournamentPortal.HomeHref(tournamentId)}/{TournamentPortal.SquadsSegment}/{Uri.EscapeDataString(squadId)}/score-sheet";

    extension(IEndpointRouteBuilder endpoints)
    {
        public void MapScoreSheet()
            => endpoints.MapGet(Route, GetAsync).RequireAuthorization(TournamentAreas.ScoresPolicy);
    }

    internal static async Task<IResult> GetAsync(
        string id,
        string squadId,
        ITournamentsApi tournamentsApi,
        HttpContext context,
        ILogger<TournamentAreaCatalog> logger,
        CancellationToken cancellationToken)
    {
        try
        {
            // Refit 18 puts a failed send in the response; reading the body can still throw.
            using var response = await tournamentsApi.GetSquadScoreSheetAsync(id, squadId, cancellationToken);

            if (response.IsSuccessStatusCode && response.Content is { } content)
            {
                var pdf = await content.ReadAsByteArrayAsync(cancellationToken);

                var disposition = new ContentDispositionHeaderValue("inline");
                disposition.SetHttpFileName(
                    content.Headers.ContentDisposition?.FileNameStar
                        ?? content.Headers.ContentDisposition?.FileName?.Trim('"')
                        ?? "scores.pdf");
                context.Response.Headers.ContentDisposition = disposition.ToString();

                return Results.File(pdf, MediaTypeNames.Application.Pdf);
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                return Results.LocalRedirect("/account/logout");
            }

            logger.LogScoreSheetFailed(id, squadId, (int?)response.StatusCode, response.Error);

            return response.StatusCode switch
            {
                HttpStatusCode.NotFound => Message("This squad has no scores to print.", StatusCodes.Status404NotFound),
                HttpStatusCode.Forbidden => Message("You may not print these scores.", StatusCodes.Status403Forbidden),
                _ => Failed()
            };
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException)
        {
            logger.LogScoreSheetFailed(id, squadId, null, ex);
            return Failed();
        }
    }

    private static IResult Failed()
        => Message("The score sheet could not be made. Close this tab and try again.", StatusCodes.Status502BadGateway);

    private static IResult Message(string text, int status)
        => Results.Text(text, "text/plain; charset=utf-8", statusCode: status);
}

internal static partial class ScoreSheetLogMessages
{
    [LoggerMessage(Level = LogLevel.Warning,
        Message = "No score sheet for tournament {TournamentId}, squad {SquadId}: API status {Status}")]
    public static partial void LogScoreSheetFailed(
        this ILogger<TournamentAreaCatalog> logger,
        string tournamentId, string squadId, int? status, Exception? exception);
}
```

`Program.cs`, after `app.MapTournamentPortal(pages);`:

```csharp
app.MapScoreSheet();
```

It is not inside `MapTournamentPortal`, which tests build with no API client.

### Docs

- **New** `docs/help/tournament-scores.md`: who sees the page; choosing a squad; what Pos, +/-, the fills, the blue bar, the cut line, "Did not finish" and "Advanced on" mean; that scores come from the management software and a reload shows a new import; printing.
- `docs/policies/README.md`, a row:
  `` | `Permission:Scores.View` | Dynamic (single permission) | Caller holds `Scores.View`; Admin (through `Permissions.List`), Webmaster, Manager and Tournament Director (seeded) | `GetSquadScoresEndpoint` (`GET /tournaments/{id}/squads/{squadId}/scores`), `PrintSquadScoresEndpoint` (`GET /tournaments/{id}/squads/{squadId}/score-sheet`); opens the Tournament Portal's **Scores** page and its score sheet | [tournament-scores.md](../help/tournament-scores.md) | ``
- `docs/design/tournament-portal/README.md`, decisions, numbered after the last there (D-106 when this was written):
  - `Scores.View` opens Scores: Admin, Webmaster, Tournament Director, Manager.
  - The staff page shows the public page's marks and cut, plus Pos, and prints a sheet.
  - Score entry is its own screen, by lane pair, reached from this page. The page is then the standings and may be renamed.
  - The printed sheet says "Unofficial" until the squad is complete, once score entry brings completion.
- `docs/ubiquitous-language.md`: **Score Sheet**, "The printed list of one squad's scores and cut line."

### Tests

| Test | Covers |
| --- | --- |
| `ScoresPageTests` (bUnit) | each state, partly imported and no cut ratio among them; goes to the current squad; no redirect once the path has changed; print link only with scores; Try again |
| `StaffScoreTableTests` (bUnit) | Pos and order; cut row after the last advancer, none with no cut; did-not-finish group with no Pos; fills, bar and screen reader words; every data row has one `td` for each heading |
| `SquadScoresMappingExtensionsTests` (edit) | marks come from the response; unknown earlier squad says "an earlier squad" |
| `ScoreSheetEndpointTests` | PDF with an `inline` header and the API's file name; 404, 403, 401 and 502 answers; refused without the permission; every failure has a body |
| area catalog and sidebar tests (edit) | `Scores` shows for its permission, not for teams |
| `tests/e2e/PortalScores.spec.ts` | opens from the sidebar; the squad stays when moving from Lane Assignments; cut line and did-not-finish group; refused without the permission; phone row opens to games and total; the print link |

The print link: headless Chromium downloads a PDF instead of showing it, so the spec checks the link has `target="_blank"` and reads its address with `page.request.get`, asserting status 200, `application/pdf` and `inline`.

`tests/e2e/mock-api/mock-api-server.ts`: for the lane assignment portal tournament, `GET /tournaments/{id}/squads/{squadId}/scores` (first squad: finished bowlers, a cut, one did not finish; the others: empty lists; an unknown squad: 404) and `GET .../score-sheet`, answered before the JSON routes:

```ts
res.writeHead(200, {
  'Content-Type': 'application/pdf',
  'Content-Disposition': 'attachment; filename="scores.pdf"',
});
res.end('%PDF-1.4\n%%EOF');
```

`tests/e2e/SquadScores.spec.ts` passes unchanged, which shows the public page looks the same.

### Check while building

- The cut line and group rows span the table on a phone, and tapping them does nothing.
- Dark mode on a phone on two or three other pages that use `neba-data-table`, after the rules below.
- Found while building: the Stats page hard-codes dark text and has no dark colors, so `SeasonStats.razor.css` keeps its phone rows light.
- Changed in PR review: "partly imported" and the cut line's place are worked out once, on `SquadStandings`, and sent to the website and the sheet. The code drafts above that work them out again are out of date.
- `ContentDispositionHeaderValue` here is `Microsoft.Net.Http.Headers`, not the `System.Net.Http.Headers` one.

### Mockups

In `docs/plans/mockups/tournament-portal-squad-scores/`, with made-up bowlers. Open each in a browser; the bar at the top switches the variations. Confirmed on 2026-12-27.

- `option-1.html`: **chosen**. The screen as a table that reads like the printed sheet. On a phone, a tap shows a bowler's games and total.
- `option-2.html`: set aside. Entry works by lane pair and this list is sorted by score.
- `score-sheet.html`: the printed sheet on US Letter, with switches for the Pos column and a tournament with no logo.

## Commit plan

In this order. Each commit builds and passes its own tests. Tick a box when its commit is in. Every message ends with:

```
Co-Authored-By: Claude Sonnet 5.6 <noreply@anthropic.com>
```

- [x] **1. Add the plan for squad scores in the Tournament Portal**
  - `docs/plans/tournament-portal-squad-scores.md`, `docs/plans/mockups/tournament-portal-squad-scores/`
  - So the work has its source in the branch.
- [x] **2. Work out squad score marks in the domain**
  - `SquadScoreMarks.cs`, `SquadScoreMarksTests`, `StandingFactory`, `SquadStandingsFactory`
  - Screen and print must agree on +/-, high games and 800 blocks, so one place decides them.
- [x] **3. Share the squad standings reader and send the marks**
  - `SquadScoreRowDto.cs` and `SquadStandingsDto.cs` (moved), `SquadStandingsReader.cs`, `SquadStandingsResponseMapping.cs`, `ApplicationConfiguration.cs`, `ListSquadScores/` (handler, endpoint, Summary), `SquadScoreRowResponse.cs`, the two score row factories, `SquadStandingsDtoFactory.cs`, `SquadScoresDtoFactory.cs`, the reader and `ListSquadScores` tests and snapshots, the new members in `mock-api-server.ts`, with values that match each row's games
  - Three use cases need the same standings.
- [x] **4. Take score marks from the API on the tournament page**
  - `SquadScoresMappingExtensions.cs`, `SquadSheetViewModel.cs` and their tests
  - The website stops working out the same marks a second time. `SquadScores.spec.ts` passes unchanged.
- [x] **5. Add the permission to view scores**
  - `Permission.cs`, `SecurityRoleSeeder.cs`, tests that list role permissions
  - The endpoints and pages that follow need it.
- [x] **6. Add the API for one squad's scores**
  - `GetSquadScores/`, `GetSquadScoresResponse.cs`, `ITournamentsApi.GetSquadScoresAsync`, factories and tests, the `Scores.View` row in `docs/policies/README.md`
  - Staff see one squad at a time, whatever the public switch says.
- [x] **7. Read stored files as bytes and turn images into PNG**
  - `IFileStorageService.cs`, `AzureBlobStorageService.cs`, `IImageResizer.cs`, `ImageSharpResizer.cs` and their tests
  - A printed logo needs both.
- [x] **8. Add the shared layout for printed reports**
  - `Directory.Packages.props`, `Neba.Api.csproj`, `Reports/`, the existing ADR-0012
  - The first use of QuestPDF, set apart so later reports can reuse it.
- [x] **9. Lay out the squad score sheet**
  - `SquadScoreSheetDocument.cs`, `SquadScoreSheetDto`, its factory and `SquadScoreSheetDocumentTests`; `ReportDocument.cs` (logos centered in their boxes)
  - The look can be reviewed on its own, against `score-sheet.html`.
- [x] **10. Add the API for the squad score sheet**
  - `PrintSquadScores/` (query, handler, endpoint, validator, Summary), `TournamentErrors.cs`, `ITournamentsApi.GetSquadScoreSheetAsync`, tests, the policy row
  - Gives the sheet its data and serves the PDF.
- [x] **11. Show the score sheet in the browser**
  - `ScoreSheetEndpoint.cs`, `Program.cs`, `TournamentAreas.ScoresPolicy` (the constant alone), `ScoreSheetEndpointTests`
  - A link can open the PDF in a new tab. It lands before the page that links to it.
- [x] **12. Paint phone table rows for dark mode**
  - `wwwroot/neba-data-table.css`
  - Every table with the phone layout is hard to read in dark mode, this page's too.
- [x] **13. Add the Scores page to the Tournament Portal**
  - `TournamentAreas.cs`, `TournamentAreaCatalog.cs`, `ScoresPage.razor` (with `.razor.cs`, `.razor.css`), `StaffScoreTable.razor` (with `.razor.css`), `docs/help/tournament-scores.md`, the help link in the policy row, bUnit, area and sidebar tests
  - The feature staff see.
- [x] **14. Test the Scores page in the browser**
  - `tests/e2e/PortalScores.spec.ts`, routes in `mock-api-server.ts`
  - Covers the sidebar, the squad choice, the phone layout and the print link.
- [x] **15. Record the score page decisions**
  - `docs/design/tournament-portal/README.md`, `docs/ubiquitous-language.md`
  - Score entry starts from these.
- [x] **16. Run dotnet format**
  - Run `dotnet format` at the repo root and commit what it changed, by name. If nothing changed, tick the box without committing.
