using System.Text.Json;
using System.Text.Json.Serialization;

namespace Neba.Api.TaxBandits;

// The shapes TaxBandits sends and takes. Sealed classes, never records, so nothing prints a TIN.
// The status and list replies are an assumed shape until the sandbox checkout confirms them.
internal static class TaxBanditsJson
{
    // PascalCase on the wire; the Web defaults would camel-case.
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
    };
}

internal sealed class TokenResponse
{
    public string? AccessToken { get; init; }

    public int ExpiresIn { get; init; }
}

internal sealed class SubmitRequest
{
    public required SubmitDetails TINMatchingDetails { get; init; }
}

internal sealed class SubmitDetails
{
    public required IReadOnlyList<Recipient> Recipients { get; init; }
}

internal sealed class Recipient
{
    public required string SequenceId { get; init; }

    public required string Name { get; init; }

    public required string TINType { get; init; }

    public required string TIN { get; init; }

    public bool IsForeign { get; init; }
}

internal sealed class ApiError
{
    public string? Id { get; init; }
}

internal sealed class ReplyRecord
{
    public string? SubmissionId { get; init; }

    public string? RecordId { get; init; }

    public string? SequenceId { get; init; }

    public string? Status { get; init; }

    public int? NumOfAttemptsRmng { get; init; }

    public ApiError[]? Errors { get; init; }
}

internal sealed class RecordSet
{
    public ReplyRecord[]? SuccessRecords { get; init; }

    public ReplyRecord[]? ErrorRecords { get; init; }
}

internal sealed class SubmitResponse
{
    public string? SubmissionId { get; init; }

    public RecordSet? TINMatchingRecords { get; init; }

    public ApiError[]? Errors { get; init; }
}

internal sealed class StatusResponse
{
    public string? SubmissionId { get; init; }

    public ReplyRecord[]? TINMatchingRecords { get; init; }
}

internal sealed class ListResponse
{
    public string? SubmissionId { get; init; }

    public ReplyRecord[]? TINMatchingRecords { get; init; }
}
