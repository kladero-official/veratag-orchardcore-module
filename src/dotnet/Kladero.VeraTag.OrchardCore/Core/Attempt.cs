namespace Kladero.VeraTag.OrchardCore.Core;

public sealed record Attempt(int HttpResponseCode, string HttpStatusText, string Message, bool Ok, long? ReceivedDisclosureEntryCount, string StatusSource, [property: System.Text.Json.Serialization.JsonPropertyName("updated_at")] string UpdatedAt);
