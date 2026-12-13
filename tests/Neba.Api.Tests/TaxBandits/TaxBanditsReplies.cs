using System.Text.Json.Nodes;

namespace Neba.Api.Tests.TaxBandits;

/// <summary>
/// The replies the sandbox checkout recorded, so the adapter tests answer as TaxBandits did.
/// </summary>
internal static class TaxBanditsReplies
{
    public const string AccessToken = "access-token-made-up";

    public static string Token => Read("token-200");

    public static string WrongReferenceToken => Read("wrong-reference-token-401");

    public static string Accepted => Read("submit-fail-200");

    public static string AcceptedAlreadyFailed => Read("submit-repeat-200");

    public static string LockedTin => Read("submit-no-tries-400");

    public static string StatusFailed => Read("status-fail-200");

    public static string StatusMatched => Read("status-match-200");

    public static string StatusUnknown => Read("status-unknown-404");

    public static string Businesses => Read("business-list-200");

    public static string Requests => Read("list-200");

    // Seen on 2026-12-13; the checkout does not record it.
    public const string NoRequests =
        """{"Business":null,"TINMatchingRecords":null,"TotalRecords":0,"Errors":[{"Id":"F00-100198","Name":"NotFound"}]}""";

    /// <summary>The request id the recorded reply answers.</summary>
    public static Guid RequestIdOf(string reply)
    {
        var records = JsonNode.Parse(reply)!["TINMatchingRecords"]!;
        var record = records["SuccessRecords"]?[0] ?? records["ErrorRecords"]![0];

        return Guid.Parse((string)record!["SequenceId"]!);
    }

    public static string Field(string reply, params string[] path)
        => path.Aggregate(JsonNode.Parse(reply)!, (node, key) =>
            int.TryParse(key, System.Globalization.CultureInfo.InvariantCulture, out var index) ? node[index]! : node[key]!)
            .ToString();

    private static string Read(string name)
        => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TaxBandits", "Replies", $"{name}.json"));
}
