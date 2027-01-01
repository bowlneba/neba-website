using System.Globalization;

using Humanizer;

using Neba.Api.Contracts.Tournaments.TournamentReports;
using Neba.ServiceDefaults.Time;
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
                SavedCopy = response.SavedCopy?.ToViewModel(response.CanSave),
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
        public SavedCopyViewModel ToViewModel(bool canRemake)
            => new()
            {
                ArtifactId = saved.ArtifactId,
                SavedText = "Saved " + Format(saved.SavedAtUtc, "MMM d, yyyy h:mm tt"),
                OutdatedText = saved.OutdatedAtUtc is { } changed ? Outdated(changed, canRemake) : null
            };
    }

    // Without a Remake button nothing is being made, and there is nothing to choose.
    private static string Outdated(DateTimeOffset changed, bool canRemake)
    {
        var what = $"Scores or match play changed {Format(changed, "MMM d, h:mm tt")}.";

        return canRemake ? what + " A new copy is being made. If this message stays, choose Remake." : what;
    }

    private static string? VersionLabel(string? version)
        => version == "BeforeRollCall" ? "Before roll call" : version;

    private static string Format(DateTimeOffset time, string format)
        => NebaTime.ToEastern(time).ToString(format, CultureInfo.InvariantCulture);
}