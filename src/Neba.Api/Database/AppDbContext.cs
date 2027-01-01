using System.Drawing;

using Ardalis.SmartEnum.EFCore;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database.Configurations;
using Neba.Api.Database.Converters;
using Neba.Api.Database.Entities;
using Neba.Api.Domain;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.BowlingCenters.Domain;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Features.HallOfFame.Domain;
using Neba.Api.Features.Memberships.Domain;
using Neba.Api.Features.News.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Sponsors.Domain;
using Neba.Api.Features.Stats.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Uploads;

namespace Neba.Api.Database;

internal sealed class AppDbContext(
    DbContextOptions<AppDbContext> options)
    : DbContext(options)
{
    public const string DefaultSchema = "app";
    public const string HistoricalSchema = "historical";
    public const string StagingSchema = "staging";
    public const string FinancialSchema = "financial";

    public const string MigrationsHistoryTableName = "__EFMigrationsHistory";

    internal DbSet<PendingUpload> PendingUploads
        => Set<PendingUpload>();

    public DbSet<BowlingCenter> BowlingCenters
        => Set<BowlingCenter>();

    public DbSet<Bowler> Bowlers
        => Set<Bowler>();

    public DbSet<Tournament> Tournaments
        => Set<Tournament>();

    public DbSet<Series> Series
        => Set<Series>();

    public DbSet<SideCut> SideCuts
        => Set<SideCut>();

    internal DbSet<HistoricalTournamentChampion> HistoricalTournamentChampions
        => Set<HistoricalTournamentChampion>();

    internal DbSet<HistoricalTournamentEntry> HistoricalTournamentEntries
        => Set<HistoricalTournamentEntry>();

    internal DbSet<HistoricalTournamentResult> HistoricalTournamentResults
        => Set<HistoricalTournamentResult>();

    internal DbSet<HistoricalMatchPlayResult> HistoricalMatchPlayResults
        => Set<HistoricalMatchPlayResult>();

    public DbSet<HallOfFameInduction> HallOfFameInductions
        => Set<HallOfFameInduction>();

    public DbSet<Season> Seasons
        => Set<Season>();

    public DbSet<Sponsor> Sponsors
        => Set<Sponsor>();

    public DbSet<BowlerSeasonStats> BowlerSeasonStats
        => Set<BowlerSeasonStats>();

    public DbSet<OilPattern> OilPatterns
        => Set<OilPattern>();

    public DbSet<Article> Articles
        => Set<Article>();

    public DbSet<SquadScore> SquadScores
        => Set<SquadScore>();

    public DbSet<Registration> Registrations
        => Set<Registration>();

    public DbSet<FineTemplate> FineTemplates
        => Set<FineTemplate>();

    public DbSet<BowlerFine> BowlerFines
        => Set<BowlerFine>();

    /// <summary>
    /// Gets the files that belong to tournaments.
    /// </summary>
    public DbSet<TournamentArtifact> TournamentArtifacts
        => Set<TournamentArtifact>();

    /// <summary>Each tournament's saved side prizes.</summary>
    internal DbSet<TournamentPrizeList> TournamentPrizeLists
        => Set<TournamentPrizeList>();

    internal DbSet<SidePrizeFund> SidePrizeFunds
        => Set<SidePrizeFund>();

    /// <summary>Each tournament's lineage amounts and official figures.</summary>
    internal DbSet<TournamentLineage> TournamentLineages
        => Set<TournamentLineage>();

    internal DbSet<BowlerTaxProfile> BowlerTaxProfiles
        => Set<BowlerTaxProfile>();

    internal DbSet<TaxReturn> TaxReturns
        => Set<TaxReturn>();

    internal DbSet<TaxFiling> TaxFilings
        => Set<TaxFiling>();

    internal DbSet<TaxPayAmount> TaxPayAmounts
        => Set<TaxPayAmount>();

    internal DbSet<TaxPayYear> TaxPayYears
        => Set<TaxPayYear>();

    internal DbSet<TaxPayAmountChange> TaxPayAmountChanges
        => Set<TaxPayAmountChange>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new BowlingCenterConfiguration());
        modelBuilder.ApplyConfiguration(new BowlerConfiguration());
        modelBuilder.ApplyConfiguration(new BowlerSsnConfiguration());
        modelBuilder.ApplyConfiguration(new BowlerMembershipConfiguration());
        modelBuilder.ApplyConfiguration(new HallOfFameInductionConfiguration());
        modelBuilder.ApplyConfiguration(new SeasonConfiguration());
        modelBuilder.ApplyConfiguration(new BowlerOfTheYearAwardConfiguration());
        modelBuilder.ApplyConfiguration(new HighAverageAwardConfiguration());
        modelBuilder.ApplyConfiguration(new HighBlockAwardConfiguration());
        modelBuilder.ApplyConfiguration(new SponsorConfiguration());
        modelBuilder.ApplyConfiguration(new BowlerSeasonStatsConfiguration());
        modelBuilder.ApplyConfiguration(new OilPatternConfiguration());
        modelBuilder.ApplyConfiguration(new TournamentConfiguration());
        modelBuilder.ApplyConfiguration(new TournamentFinalistConfiguration());
        modelBuilder.ApplyConfiguration(new MatchConfiguration());
        modelBuilder.ApplyConfiguration(new MatchCompetitorConfiguration());
        modelBuilder.ApplyConfiguration(new MatchGameScoreConfiguration());
        modelBuilder.ApplyConfiguration(new TournamentSponsorConfiguration());
        modelBuilder.ApplyConfiguration(new TournamentOilPatternConfiguration());
        modelBuilder.ApplyConfiguration(new SeriesConfiguration());
        modelBuilder.ApplyConfiguration(new SeriesStageConfiguration());
        modelBuilder.ApplyConfiguration(new SeriesFieldEntryConfiguration());
        modelBuilder.ApplyConfiguration(new SeriesSurvivorOutcomeConfiguration());
        modelBuilder.ApplyConfiguration(new SeriesPositionConfiguration());
        modelBuilder.ApplyConfiguration(new SeriesPrizeConfiguration());
        modelBuilder.ApplyConfiguration(new SeriesPayoutConfiguration());
        modelBuilder.ApplyConfiguration(new StageOverrideConfiguration());
        modelBuilder.ApplyConfiguration(new PointsListOverrideConfiguration());
        modelBuilder.ApplyConfiguration(new SideCutConfiguration());
        modelBuilder.ApplyConfiguration(new SideCutCriteriaGroupConfiguration());
        modelBuilder.ApplyConfiguration(new SideCutCriteriaConfiguration());
        modelBuilder.ApplyConfiguration(new TournamentSideCutConfiguration());
        modelBuilder.ApplyConfiguration(new ArticleConfiguration());
        modelBuilder.ApplyConfiguration(new SquadConfiguration());
        modelBuilder.ApplyConfiguration(new SquadScoreConfiguration());
        modelBuilder.ApplyConfiguration(new RegistrationConfiguration());
        modelBuilder.ApplyConfiguration(new FineTemplateConfiguration());
        modelBuilder.ApplyConfiguration(new BowlerFineConfiguration());
        modelBuilder.ApplyConfiguration(new TournamentArtifactConfiguration());
        modelBuilder.ApplyConfiguration(new TournamentResultConfiguration());
        modelBuilder.ApplyConfiguration(new TournamentPrizeListConfiguration());
        modelBuilder.ApplyConfiguration(new TournamentLineageConfiguration());
        modelBuilder.ApplyConfiguration(new TournamentSidePrizeConfiguration());
        modelBuilder.ApplyConfiguration(new SidePrizeFundConfiguration());
        modelBuilder.ApplyConfiguration(new SidePrizeFundContributionConfiguration());
        modelBuilder.ApplyConfiguration(new SidePrizeFundPlaceConfiguration());
        modelBuilder.ApplyConfiguration(new SidePrizeFundWinnerConfiguration());
        modelBuilder.ApplyConfiguration(new SkippedTournamentResultConfiguration());
        modelBuilder.ApplyConfiguration(new TaxReportingThresholdConfiguration());
        modelBuilder.ApplyConfiguration(new BowlerTaxProfileConfiguration());
        modelBuilder.ApplyConfiguration(new BowlerTaxHistoryEntryConfiguration());
        modelBuilder.ApplyConfiguration(new BowlerTaxDifferenceConfiguration());
        modelBuilder.ApplyConfiguration(new TaxFilingConfiguration());
        modelBuilder.ApplyConfiguration(new TaxReturnConfiguration());
        modelBuilder.ApplyConfiguration(new TaxPayAmountConfiguration());
        modelBuilder.ApplyConfiguration(new TaxPayAmountChangeConfiguration());
        modelBuilder.ApplyConfiguration(new TaxPayYearConfiguration());

        modelBuilder.ApplyConfiguration(new HistoricalTournamentChampionConfiguration());
        modelBuilder.ApplyConfiguration(new HistoricalTournamentEntryConfiguration());
        modelBuilder.ApplyConfiguration(new HistoricalTournamentResultConfiguration());
        modelBuilder.ApplyConfiguration(new HistoricalMatchPlayResultConfiguration());

        modelBuilder.ApplyConfiguration(new PendingUploadConfiguration());
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.ConfigureSmartEnum();

        configurationBuilder.Properties<BowlerId>()
            .HaveConversion<UlidTypedIdConverter<BowlerId>>();

        configurationBuilder.Properties<TaxReturnId>()
            .HaveConversion<UlidTypedIdConverter<TaxReturnId>>();

        configurationBuilder.Properties<TaxFilingId>()
            .HaveConversion<UlidTypedIdConverter<TaxFilingId>>();

        configurationBuilder.Properties<TaxPayAmountId>()
            .HaveConversion<UlidTypedIdConverter<TaxPayAmountId>>();

        configurationBuilder.Properties<BowlerMembershipId>()
            .HaveConversion<UlidTypedIdConverter<BowlerMembershipId>>();

        configurationBuilder.Properties<HallOfFameId>()
            .HaveConversion<UlidTypedIdConverter<HallOfFameId>>();

        configurationBuilder.Properties<SeasonId>()
            .HaveConversion<UlidTypedIdConverter<SeasonId>>();

        configurationBuilder.Properties<SeasonAwardId>()
            .HaveConversion<UlidTypedIdConverter<SeasonAwardId>>();

        configurationBuilder.Properties<SponsorId>()
            .HaveConversion<UlidTypedIdConverter<SponsorId>>();

        configurationBuilder.Properties<OilPatternId>()
            .HaveConversion<UlidTypedIdConverter<OilPatternId>>();

        configurationBuilder.Properties<TournamentId>()
            .HaveConversion<UlidTypedIdConverter<TournamentId>>();

        configurationBuilder.Properties<SeriesId>()
            .HaveConversion<UlidTypedIdConverter<SeriesId>>();

        configurationBuilder.Properties<SeriesStageId>()
            .HaveConversion<UlidTypedIdConverter<SeriesStageId>>();

        configurationBuilder.Properties<SeriesFieldEntryId>()
            .HaveConversion<UlidTypedIdConverter<SeriesFieldEntryId>>();

        configurationBuilder.Properties<StageOverrideId>()
            .HaveConversion<UlidTypedIdConverter<StageOverrideId>>();

        configurationBuilder.Properties<PointsListOverrideId>()
            .HaveConversion<UlidTypedIdConverter<PointsListOverrideId>>();

        configurationBuilder.Properties<SideCutId>()
            .HaveConversion<UlidTypedIdConverter<SideCutId>>();

        configurationBuilder.Properties<SideCutCriteriaGroupId>()
            .HaveConversion<UlidTypedIdConverter<SideCutCriteriaGroupId>>();

        configurationBuilder.Properties<ArticleId>()
            .HaveConversion<UlidTypedIdConverter<ArticleId>>();

        configurationBuilder.Properties<ArticleAttachmentId>()
            .HaveConversion<UlidTypedIdConverter<ArticleAttachmentId>>();

        configurationBuilder.Properties<Uri>()
            .HaveConversion<UriToStringConverter>();

        configurationBuilder.Properties<Color>()
            .HaveConversion<Converters.ColorConverter>();

        configurationBuilder.Properties<LogicalOperator>()
            .HaveConversion<SmartEnumConverter<LogicalOperator, string>>()
            .HaveMaxLength(7);

        configurationBuilder.Properties<Gender>()
            .HaveConversion<SmartEnumConverter<Gender, string>>()
            .HaveMaxLength(1);

        configurationBuilder.Properties<SquadId>()
            .HaveConversion<UlidTypedIdConverter<SquadId>>();

        configurationBuilder.Properties<SquadScoreId>()
            .HaveConversion<UlidTypedIdConverter<SquadScoreId>>();

        configurationBuilder.Properties<RegistrationId>()
            .HaveConversion<UlidTypedIdConverter<RegistrationId>>();

        configurationBuilder.Properties<FineTemplateId>()
            .HaveConversion<UlidTypedIdConverter<FineTemplateId>>();

        configurationBuilder.Properties<BowlerFineId>()
            .HaveConversion<UlidTypedIdConverter<BowlerFineId>>();

        configurationBuilder.Properties<TournamentArtifactId>()
            .HaveConversion<UlidTypedIdConverter<TournamentArtifactId>>();

        configurationBuilder.Properties<TournamentFinalistId>()
            .HaveConversion<UlidTypedIdConverter<TournamentFinalistId>>();

        configurationBuilder.Properties<MatchId>()
            .HaveConversion<UlidTypedIdConverter<MatchId>>();

        configurationBuilder.Properties<TournamentResultId>()
            .HaveConversion<UlidTypedIdConverter<TournamentResultId>>();

        configurationBuilder.Properties<TournamentLineageId>()
            .HaveConversion<UlidTypedIdConverter<TournamentLineageId>>();

        configurationBuilder.Properties<TournamentPrizeListId>()
            .HaveConversion<UlidTypedIdConverter<TournamentPrizeListId>>();

        configurationBuilder.Properties<TournamentSidePrizeId>()
            .HaveConversion<UlidTypedIdConverter<TournamentSidePrizeId>>();
        configurationBuilder.Properties<SidePrizeFundId>()
            .HaveConversion<UlidTypedIdConverter<SidePrizeFundId>>();
        configurationBuilder.Properties<SidePrizeFundContributionId>()
            .HaveConversion<UlidTypedIdConverter<SidePrizeFundContributionId>>();
        configurationBuilder.Properties<SidePrizeFundPlaceId>()
            .HaveConversion<UlidTypedIdConverter<SidePrizeFundPlaceId>>();
        configurationBuilder.Properties<SidePrizeFundWinnerId>()
            .HaveConversion<UlidTypedIdConverter<SidePrizeFundWinnerId>>();
    }
}