using System.Text.Json;
using Ledger.Domain;
using Microsoft.AspNetCore.Http;

namespace Ledger.Api;

internal sealed record CreateSuspenseRequest(TransactionReference Reference, Money Amount)
{
    private static readonly JsonDocumentOptions StrictJson = new() { AllowDuplicateProperties = false };

    public static async Task<(CreateSuspenseRequest? Request, InvalidRequest? Error)> ReadAsync(HttpRequest httpRequest)
    {
        if (!httpRequest.HasJsonContentType())
        {
            return (null, new InvalidRequest("The content type must be application/json."));
        }

        try
        {
            using var document = await JsonDocument.ParseAsync(
                httpRequest.Body, StrictJson, httpRequest.HttpContext.RequestAborted);
            return Parse(document.RootElement);
        }
        catch (Exception exception) when (exception is JsonException or BadHttpRequestException)
        {
            return (null, new InvalidRequest("The request body must be a valid JSON object."));
        }
    }

    private static (CreateSuspenseRequest? Request, InvalidRequest? Error) Parse(JsonElement body)
    {
        if (body.ValueKind != JsonValueKind.Object)
        {
            return (null, new InvalidRequest("The request body must be a valid JSON object."));
        }

        var submittedReference = ReadString(body, "reference");

        if (!TransactionReference.TryCreate(submittedReference, out var reference))
        {
            return (null, new InvalidRequest(ReferenceRequirement, submittedReference));
        }

        if (!body.TryGetProperty("amountMinor", out var amount)
            || amount.ValueKind != JsonValueKind.Number
            || !amount.TryGetInt64(out var minor)
            || minor <= 0)
        {
            return (null, new InvalidRequest("amountMinor must be a positive whole number of cents.", submittedReference));
        }

        return (new CreateSuspenseRequest(reference, Money.FromMinor(minor)), null);
    }

    public static readonly string ReferenceRequirement =
        $"The reference must contain 1 to {TransactionReference.MaxLength} letters, digits, dots, hyphens, underscores or tildes.";

    private static string? ReadString(JsonElement body, string property)
    {
        if (!body.TryGetProperty(property, out var element) || element.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        try
        {
            return element.GetString();
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }
}
