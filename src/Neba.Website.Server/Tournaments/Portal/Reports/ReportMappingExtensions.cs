using System.Globalization;

using Humanizer;

using Neba.Api.Contracts.Tournaments.TournamentReports;
using Neba.Website.Server.Time;

namespace Neba.Website.Server.Tournaments.Portal.Reports;

internal static class ReportMappingExtensions
{
    extension(TournamentReportResponse response)
    {
        public ReportViewModel ToViewModel()
            => new()
            {
                Report = response.Report,
                Name = response.Name,
                Description = response.Description,
                CannotPrintReason = response.CannotPrintReason,
                Version = response.CannotPrintReason is null ? VersionLabel(response.Version) : null,
                Warnings = response.Warnings,
                CanSave = response.CanSave,
                SaveNote = response.SaveNote,
                SavedCopy = response.SavedCopy?.ToViewModel(),
                Rounds = [.. response.Rounds.Select(round => round.ToViewModel())]
            };
    }

    extension(ReportRoundResponse round)
    {
        public ReportRoundViewModel ToViewModel()
        {
            var count = "sheet".ToQuantity(round.SheetCount, formatProvider: DisplayCulture.English);

            return new()
            {
                Size = round.Size,
                Name = round.Name,
                CountText = round.UndeterminedCount == 0
                    ? count
                    : $"{count}, {round.UndeterminedCount.ToString(CultureInfo.InvariantCulture)} not yet determined",
                HasUndetermined = round.UndeterminedCount > 0,
                IsAllUndetermined = round.UndeterminedCount == round.SheetCount
            };
        }
    }

    extension(SavedReportResponse saved)
    {
        public SavedCopyViewModel ToViewModel()
            => new()
            {
                ArtifactId = saved.ArtifactId,
                SavedText = "Saved " + Format(saved.SavedAtUtc, "MMM d, yyyy h:mm tt"),
                OutdatedText = saved.OutdatedAtUtc is { } changed
                    ? $"Scores or match play changed {Format(changed, "MMM d, h:mm tt")}. A new copy is being made. If this message stays, choose Remake."
                    : null
            };
    }

    private static string? VersionLabel(string? version)
        => version == "BeforeRollCall" ? "Before roll call" : version;

    private static string Format(DateTimeOffset time, string format)
        => EasternTime.From(time).ToString(format, CultureInfo.InvariantCulture);
}
