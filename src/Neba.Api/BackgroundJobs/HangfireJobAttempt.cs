using System.Globalization;

namespace Neba.Api.BackgroundJobs;

// AutomaticRetryAttribute counts earlier retries in the RetryCount job parameter. Not for jobs marked
// [NoAutomaticRetry].
internal sealed class HangfireJobAttempt(HangfireSettings settings)
    : IJobAttempt
{
    private const string RetryCountParameter = "RetryCount";

    public bool IsFinal
    {
        get
        {
            if (AmbientJobConsole.Context is not { } context)
            {
                return false;
            }

            var stored = context.Connection.GetJobParameter(context.BackgroundJob.Id, RetryCountParameter);
            var retries = int.TryParse(stored, NumberStyles.Integer, CultureInfo.InvariantCulture, out var count)
                ? count
                : 0;

            return retries >= settings.AutomaticRetryAttempts;
        }
    }
}
