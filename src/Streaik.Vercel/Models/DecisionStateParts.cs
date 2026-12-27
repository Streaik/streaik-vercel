using System.Text.Json;
using System.Text.Json.Serialization;

namespace Streaik.Vercel.Models;

[JsonConverter(typeof(DecisionStatePartJsonConverter))]
public abstract record DecisionStatePart
{
    [JsonPropertyName("type")]
    [JsonPropertyOrder(-1)]
    public abstract string Type { get; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record DecisionTextPart([property: JsonPropertyName("text"), JsonRequired] string Text) : DecisionStatePart
{
    public override string Type => "text";

    [JsonPropertyName("providerOptions")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Dictionary<string, JsonElement>? ProviderOptions { get; init; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record DecisionJsonPart([property: JsonPropertyName("value"), JsonRequired] JsonElement Value) : DecisionStatePart
{
    public override string Type => "json";
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record DecisionFilePart(
    [property: JsonPropertyName("mediaType"), JsonRequired] string MediaType,
    [property: JsonPropertyName("data"), JsonRequired] DecisionFileData Data) : DecisionStatePart
{
    public override string Type => "file";

    [JsonPropertyName("filename")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Filename { get; init; }

    [JsonPropertyName("providerOptions")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Dictionary<string, JsonElement>? ProviderOptions { get; init; }
}

[JsonConverter(typeof(DecisionFileDataJsonConverter))]
public abstract record DecisionFileData
{
    [JsonPropertyName("type")]
    [JsonPropertyOrder(-1)]
    public abstract string Type { get; }
}

/// <summary>Inline bytes, represented as base64 on the JSON wire.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record DecisionFileBytes([property: JsonPropertyName("data"), JsonRequired] string Data) : DecisionFileData
{
    public override string Type => "data";
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record DecisionFileUrl([property: JsonPropertyName("url"), JsonRequired] Uri Url) : DecisionFileData
{
    public override string Type => "url";

    [JsonPropertyName("originalUrl")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? OriginalUrl { get; init; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record DecisionFileReference(
    [property: JsonPropertyName("reference"), JsonRequired] Dictionary<string, string> Reference) : DecisionFileData
{
    public override string Type => "reference";
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record DecisionFileText([property: JsonPropertyName("text"), JsonRequired] string Text) : DecisionFileData
{
    public override string Type => "text";
}
