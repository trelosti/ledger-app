using System.Text.Json;
using Ledger.Domain;
using Microsoft.AspNetCore.Http;

namespace Ledger.Api;

internal sealed record CreateSuspenseRequest(TransactionReference Reference, Money Amount)
{
    private static readonly JsonDocumentOptions StrictJson = new() { AllowDuplicateProperties = false };

    public static async Task<(CreateSuspenseRequest? Request, string? Error)> ReadAsync(HttpRequest httpRequest)
    {
        if (!httpRequest.HasJsonContentType())
        {
            return (null, "The content type must be application/json.");
        }

        try
        {
            using var document = await JsonDocument.ParseAsync(
                httpRequest.Body, StrictJson, httpRequest.HttpContext.RequestAborted);
            return Parse(document.RootElement);
        }
        catch (Exception exception) when (exception is JsonException or BadHttpRequestException)
        {
            return (null, "The request body must be a valid JSON object.");
        }
    }

    private static (CreateSuspenseRequest? Request, string? Error) Parse(JsonElement body)
    {
        if (body.ValueKind != JsonValueKind.Object)
        {
            return (null, "The request body must be a valid JSON object.");
        }

        if (!TryReadReference(body, out var reference))
        {
            return (null, ReferenceRequirement);
        }

        if (!body.TryGetProperty("amountMinor", out var amount)
            || amount.ValueKind != JsonValueKind.Number
            || !amount.TryGetInt64(out var minor)
            || minor <= 0)
        {
            return (null, "amountMinor must be a positive whole number of cents.");
        }

        return (new CreateSuspenseRequest(reference!, Money.FromMinor(minor)), null);
    }

    public static readonly string ReferenceRequirement =
        $"The reference must contain 1 to {TransactionReference.MaxLength} letters, digits, dots, hyphens, underscores or tildes.";

    private static bool TryReadReference(JsonElement body, out TransactionReference? reference)
    {
        reference = null;

        if (!body.TryGetProperty("reference", out var element) || element.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        try
        {
            return TransactionReference.TryCreate(element.GetString(), out reference);
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }
}
