using Neba.Api.Features.Bowlers;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.HallOfFame;
using Neba.Api.Features.Stats.GetSeasonStats;
using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.FinalsReports;
using Neba.Api.Features.Tournaments.LineageReports;
using Neba.Api.Features.Tournaments.PrizeListReports;
using Neba.Api.Messaging;
using Neba.Api.Security.Password;

namespace Neba.Api;

/// <summary>
/// Extension methods to add application dependencies to the service collection.
/// </summary>
public static class ApplicationConfiguration
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Adds application dependencies to the service collection.
        /// </summary>
        /// <returns>
        /// The updated service collection.
        /// </returns>
        public IServiceCollection AddApplication()
        {
            services.AddMessaging();
            services.AddServices();

            return services;
        }

        internal void AddServices()
        {
            services.AddSingleton<ISeasonStatsCalculator, SeasonStatsCalculator>();
            services.AddSingleton<IBowlerOfTheYearRaceCalculator, BowlerOfTheYearRaceCalculator>();
            services.AddSingleton<IHallOfFamePointsCalculator, HallOfFamePointsCalculator>();
            services.AddScoped<HallOfFamePointsReader>();
            services.AddScoped<DefendingTeamsReader>();
            services.AddScoped<TournamentSeriesReader>();
            services.AddScoped<BowlerTitlesReader>();
            services.AddScoped<QualifyingFieldReader>();
            services.AddScoped<SquadStandingsReader>();
            services.AddScoped<ReportHeadingReader>();
            services.AddScoped<FinalsCutReader>();
            services.AddScoped<FinalsMatchPlayReader>();
            services.AddScoped<FinalsReportBuilder>();
            services.AddScoped<SavedReportWriter>();
            services.AddScoped<TournamentEntryCountReader>();
            services.AddScoped<LineageReader>();
            services.AddScoped<LineageWriter>();
            services.AddScoped<PrizeListReader>();
            services.AddScoped<PrizeListWriter>();
            services.AddScoped<SidePrizeFundReader>();
            services.AddScoped<BowlerSsnStore>();
            services.AddScoped<PasswordChangedNotifier>();
        }
    }
}