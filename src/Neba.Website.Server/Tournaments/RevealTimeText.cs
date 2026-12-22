using System.Globalization;

namespace Neba.Website.Server.Tournaments;

/// <summary>
/// How an oil pattern's reveal time reads on the pages that show it.
/// </summary>
internal static class RevealTimeText
{
    extension(DateTime localRevealTime)
    {
        public string ToRevealText()
            => localRevealTime.ToString("MMMM d, yyyy, h:mm tt", CultureInfo.InvariantCulture);
    }
}
