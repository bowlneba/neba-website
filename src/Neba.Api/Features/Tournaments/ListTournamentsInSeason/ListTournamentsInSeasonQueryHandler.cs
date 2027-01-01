using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Database.Configurations;
using Neba.Api.Database.Entities;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;
using Neba.Api.Storage;

namespace Neba.Api.Features.Tournaments.ListTournamentsInSeason;

internal sealed class ListTournamentsInSeasonQueryHandler(
    AppDbContext appDbContext,
    IFileStorageService fileStorageService,
    TimeProvider timeProvider,
    DefendingTeamsReader defendingTeamsReader,
    TournamentSeriesReader tournamentSeriesReader)
    : IQueryHandler<ListTournamentsInSeasonQuery, IReadOnlyCollection<SeasonTournamentDto>>
{
    private readonly IQueryable<Tournament> _tournaments =
        appDbContext.Tournaments.AsNoTracking();
    private readonly IQueryable<HistoricalTournamentChampion> _historicalTournamentChampions =
        appDbContext.HistoricalTournamentChampions.AsNoTracking();

    private readonly IFileStorageService _fileStorageService = fileStorageService;

    public async Task<IReadOnlyCollection<SeasonTournamentDto>> HandleAsync(ListTournamentsInSeasonQuery query, CancellationToken cancellationToken)
    {
        var rows = await _tournaments
            .Where(tournament => tournament.SeasonId == query.SeasonId)
            .Select(tournament => new
            {
                DbId = EF.Property<int>(tournament, ShadowIdConfiguration.DefaultPropertyName),
                tournament.Id,
                tournament.Name,
                Season = new SeasonTournamentSeasonDto
                {
                    Id = tournament.Season.Id,
                    Description = tournament.Season.Description,
                    StartDate = tournament.Season.StartDate,
                    EndDate = tournament.Season.EndDate
                },
                tournament.StartDate,
                tournament.EndDate,
                tournament.StatsEligible,
                Status = tournament.Status.Name,
                tournament.TitleEligible,
                TournamentType = tournament.TournamentType.Name,
                TournamentTypeValue = tournament.TournamentType.Value,
                BowlingCenter = tournament.BowlingCenter == null
                    ? null
                    : new SeasonTournamentBowlingCenterDto
                    {
                        Name = tournament.BowlingCenter.Name,
                        City = tournament.BowlingCenter.Address.City,
                        State = tournament.BowlingCenter.Address.Region
                    },
                Sponsors = tournament.Sponsors
                    .Select(tournamentSponsor => new
                    {
                        tournamentSponsor.Sponsor.Name,
                        tournamentSponsor.Sponsor.Slug,
                        LogoContainer = tournamentSponsor.Sponsor.Logo != null ? tournamentSponsor.Sponsor.Logo.Container : null,
                        LogoPath = tournamentSponsor.Sponsor.Logo != null ? tournamentSponsor.Sponsor.Logo.Path : null,
                        tournamentSponsor.TitleSponsor
                    }).ToList(),
                SponsorMoney = tournament.Sponsors.Sum(ts => ts.SponsorshipAmount),
                tournament.NebaAddedMoney,
                PatternLengthCategory = tournament.PatternLengthCategory == null
                    ? null
                    : tournament.PatternLengthCategory.Name,
                PatternRatioCategory = tournament.PatternRatioCategory == null
                    ? null
                    : tournament.PatternRatioCategory.Name,
                tournament.OilPatternRevealDateTime,
                tournament.EntryFee,
                RegistrationUrl = tournament.ExternalRegistrationUrl,
                TournamentLogoContainer = tournament.Logo != null
                    ? tournament.Logo.Container
                    : null,
                TournamentLogoPath = tournament.Logo != null
                    ? tournament.Logo.Path
                    : null,
                Reservations = 999, // need to replace once actual column exists
                OilPatterns = tournament.OilPatterns.Select(top => new
                {
                    top.OilPattern.Name,
                    top.OilPattern.Length,
                    top.OilPattern.Volume,
                    top.OilPattern.LeftRatio,
                    top.OilPattern.RightRatio,
                    top.OilPattern.KegelId,
                    top.TournamentRounds
                }).ToList()
            }).ToListAsync(cancellationToken);

        var dbIds = rows.ConvertAll(r => r.DbId);

        var historicalWinners = await _historicalTournamentChampions
            .Where(tc => dbIds.Contains(tc.TournamentId))
            .Select(tc => new { tc.TournamentId, tc.Bowler.Name })
            .ToListAsync(cancellationToken);

        var recordedWinners = await _tournaments
            .Where(tournament => dbIds.Contains(EF.Property<int>(tournament, ShadowIdConfiguration.DefaultPropertyName)))
            .SelectMany(tournament => tournament.Results
                .Where(result => result.Place == 1)
                .Select(result => new
                {
                    TournamentId = EF.Property<int>(tournament, ShadowIdConfiguration.DefaultPropertyName),
                    result.Bowler.Name
                }))
            .ToListAsync(cancellationToken);

        Dictionary<int, IReadOnlyCollection<Name>> winnersByTournamentDbId =
            historicalWinners.Concat(recordedWinners)
                .GroupBy(w => w.TournamentId)
                .ToDictionary(g => g.Key, g => (IReadOnlyCollection<Name>)[.. g.Select(w => w.Name)]);

        var defendingByTournament = await defendingTeamsReader.LoadAsync([.. rows.Select(row => row.Id)], cancellationToken);

        var rowIds = rows.ConvertAll(row => (TournamentId?)row.Id);

        var nextByTournament = (await _tournaments
                .Where(tournament => rowIds.Contains(tournament.PreviousTournamentId))
                .Select(tournament => new { tournament.Id, tournament.PreviousTournamentId })
                .ToListAsync(cancellationToken))
            .ToDictionary(next => next.PreviousTournamentId!.Value, next => next.Id);

        var seriesByTournament = await tournamentSeriesReader.LoadAsync([.. rows.Select(row => row.Id)], cancellationToken);

        var funds = await PublicSidePrizeFunds.LoadAsync(
            appDbContext, _fileStorageService, [.. rows.Select(row => row.Id)], cancellationToken);

        var now = timeProvider.GetUtcNow();

        return [.. rows.Select(row =>
        {
            // The title sponsor must come first: consumers show the first sponsor as the headline one.
            var sponsors = row.Sponsors
                .OrderByDescending(s => s.TitleSponsor)
                .Select(s => new SeasonTournamentSponsorDto
                {
                    Name = s.Name,
                    Slug = s.Slug,
                    LogoUrl = s.LogoContainer is not null && s.LogoPath is not null
                        ? _fileStorageService.GetBlobUri(s.LogoContainer, s.LogoPath)
                        : null
                })
                .ToArray();

            var revealed = OilPatternRevealPolicy.IsRevealed(row.OilPatternRevealDateTime, query.CallerMaySetLanePattern, now);

            var (lengthCategory, ratioCategory) = TournamentPatternCategories.Resolve(
                row.PatternLengthCategory,
                row.PatternRatioCategory,
                [.. row.OilPatterns.Select(pattern => (pattern.Length, pattern.LeftRatio, pattern.RightRatio))]);

            var logoSource = TournamentLogoResolver.Resolve(
                row.TournamentLogoContainer,
                row.TournamentLogoPath,
                row.Sponsors.Select(s => (s.TitleSponsor, s.LogoContainer, s.LogoPath)));

            return new SeasonTournamentDto
            {
                Id = row.Id,
                Name = row.Name,
                Season = row.Season,
                StartDate = row.StartDate,
                EndDate = row.EndDate,
                StatsEligible = row.StatsEligible,
                Status = row.Status,
                TitleEligible = row.TitleEligible,
                TournamentType = row.TournamentType,
                EntryFee = row.EntryFee,
                RegistrationUrl = row.RegistrationUrl,
                BowlingCenter = row.BowlingCenter,
                Sponsors = sponsors,
                AddedMoney = row.SponsorMoney + row.NebaAddedMoney,
                SponsorMoney = row.SponsorMoney,
                NebaAddedMoney = row.NebaAddedMoney,
                Reservations = row.Reservations,
                PatternLengthCategory = lengthCategory,
                PatternRatioCategory = ratioCategory,
                OilPatternRevealDateTime = query.CallerIsAuthenticated ? row.OilPatternRevealDateTime : null,
                OilPatterns = revealed
                    ? row.OilPatterns.ConvertAll(pattern => new SeasonTournamentOilPatternDto
                    {
                        Name = pattern.Name,
                        Length = pattern.Length,
                        Volume = pattern.Volume,
                        LeftRatio = pattern.LeftRatio,
                        RightRatio = pattern.RightRatio,
                        KegelId = pattern.KegelId,
                        TournamentRounds = [.. pattern.TournamentRounds.Select(r => r.Name)]
                    })
                    : [],
                LogoUrl = logoSource.Container is not null && logoSource.Path is not null
                    ? _fileStorageService.GetBlobUri(logoSource.Container, logoSource.Path)
                    : null,
                Winners = winnersByTournamentDbId.GetValueOrDefault(row.DbId, []),
                TeamSize = TournamentType.FromValue(row.TournamentTypeValue).TeamSize,
                DefendingChampions = [.. defendingByTournament.GetValueOrDefault(row.Id, []).Select(team => team.ToDto())],
                NextTournamentId = nextByTournament.TryGetValue(row.Id, out var nextId) ? nextId : null,
                Series = seriesByTournament.GetValueOrDefault(row.Id),
                SidePrizeFunds = [.. funds[row.Id].Select(fund => new SeasonTournamentSidePrizeFundDto
                {
                    Name = fund.Name,
                    Total = fund.Total,
                    SponsorNames = [.. fund.Sources.Where(source => source.SponsorSlug is not null).Select(source => source.Name)]
                })],
            };
        })];
    }
}