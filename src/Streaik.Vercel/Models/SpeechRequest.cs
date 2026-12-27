using System.Text.Json;
using System.Text.Json.Serialization;

namespace Streaik.Vercel.Models;

/// <summary>
/// Vercel Model Gateway v4 compatible request DTO for <c>POST /api/speech</c>.
/// <para>
/// This JSON shape is a public, contract-locked surface. Do not rename properties, change casing,
/// alter types, or restructure this DTO.
/// </para>
/// </summary>
public class SpeechRequest
{
    [JsonPropertyName("model")]
    public string Model { get; set; } = null!;

    [JsonPropertyName("text")]
    public string Text { get; set; } = null!;

    [JsonPropertyName("voice")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Voice { get; set; }

    [JsonPropertyName("outputFormat")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? OutputFormat { get; set; }

    [JsonPropertyName("instructions")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Instructions { get; set; }

    [JsonPropertyName("speed")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Speed { get; set; }

    [JsonPropertyName("language")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Language { get; set; }

    [JsonPropertyName("providerOptions")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Dictionary<string, JsonElement>? ProviderOptions { get; set; }

}

/// <summary>
/// Vercel Model Gateway v4 compatible response DTO for <c>POST /v1/audio/speech</c>.
/// </summary>
public class SpeechResponse
{
    [JsonPropertyName("providerMetadata")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Dictionary<string, JsonElement>? ProviderMetadata { get; set; }

    /// <summary>
    /// Generated audio. Typically a data-url string (<c>data:audio/...;base64,...</c>) but may be provider-dependent.
    /// </summary>
    [JsonPropertyName("audio")]
    public SpeechAudioResponse Audio { get; set; } = null!;

    [JsonPropertyName("warnings")]
    public IEnumerable<object> Warnings { get; set; } = [];

    [JsonPropertyName("response")]
    public ResponseData Response { get; set; } = default!;

    [JsonPropertyName("request")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public SpeechRequestItem? Request { get; set; }

    /// <summary>
    /// Usage information reported by the provider in its native JSON shape.
    /// </summary>
    [JsonPropertyName("usage")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public JsonElement? Usage { get; set; }

}
public class SpeechRequestItem
{
    /**
         * Provider HTTP request body payload (available only for providers that use HTTP requests).
         */
    [JsonPropertyName("body")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public object? Body { get; set; }
}

public class SpeechAudioResponse
{
    [JsonPropertyName("base64")]
    public string Base64 { get; set; } = null!;

    [JsonPropertyName("mediaType")]
    public string MimeType { get; set; } = null!;

    [JsonPropertyName("format")]
    public string Format { get; set; } = null!;


}
