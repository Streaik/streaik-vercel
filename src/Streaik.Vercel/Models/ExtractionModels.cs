using System.Text.Json;
using System.Text.Json.Serialization;

namespace Streaik.Vercel.Models;

/// <summary>ExtractionModelV4 call options plus the Gateway model ID. Cancellation travels over HTTP.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class ExtractionRequest : IJsonOnDeserialized
{
    [JsonPropertyName("model")] public required string Model { get; init; }
    [JsonPropertyName("state")] public required IReadOnlyList<DecisionStatePart> State { get; init; }
    [JsonPropertyName("fields")] public required IReadOnlyDictionary<string, ExtractionField> Fields { get; init; }
    [JsonPropertyName("referenceDate"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ReferenceDate { get; init; }
    [JsonPropertyName("maxOutputTokens"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? MaxOutputTokens { get; init; }
    [JsonPropertyName("reasoning"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Reasoning { get; init; }
    [JsonPropertyName("headers"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Dictionary<string, string?>? Headers { get; init; }
    [JsonPropertyName("providerOptions"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Dictionary<string, JsonElement>? ProviderOptions { get; init; }
    [JsonIgnore] public CancellationToken AbortSignal { get; init; }

    void IJsonOnDeserialized.OnDeserialized() => ExtractionValidation.Validate(this);
}

[JsonConverter(typeof(ExtractionFieldConverter))]
public abstract class ExtractionField(string type)
{
    [JsonPropertyName("type")] public string Type { get; } = type;
    [JsonPropertyName("instructions"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DecisionInput? Instructions { get; init; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class ExtractionTextField() : ExtractionField("text");
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class ExtractionDateField() : ExtractionField("date");
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class ExtractionTimeField() : ExtractionField("time");
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class ExtractionDateTimeField() : ExtractionField("datetime");

public abstract class ExtractionPrecisionField(string type) : ExtractionField(type)
{
    [JsonPropertyName("integer"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Integer { get; init; }
    [JsonPropertyName("decimals"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Decimals { get; init; }
}

public abstract class ExtractionMeasuredField(string type) : ExtractionPrecisionField(type)
{
    [JsonPropertyName("unit"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Unit { get; init; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class ExtractionNumberField() : ExtractionMeasuredField("number");
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class ExtractionDurationField() : ExtractionMeasuredField("duration");
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class ExtractionListField() : ExtractionPrecisionField("list")
{
    [JsonPropertyName("items")] public required string Items { get; init; }
}

public sealed class UnsupportedExtractionFieldException(string? type) : JsonException($"Unsupported extraction field type '{type}'.");

public sealed class ExtractionFieldConverter : DecisionVariantJsonConverter<ExtractionField>
{
    protected override Type GetVariantType(string? type) => type switch
    {
        "text" => typeof(ExtractionTextField), "date" => typeof(ExtractionDateField),
        "time" => typeof(ExtractionTimeField), "datetime" => typeof(ExtractionDateTimeField),
        "number" => typeof(ExtractionNumberField), "duration" => typeof(ExtractionDurationField),
        "list" => typeof(ExtractionListField), _ => throw new UnsupportedExtractionFieldException(type)
    };
}

public sealed class ExtractionResponse
{
    [JsonPropertyName("answers")] public required Dictionary<string, ExtractionAnswer> Answers { get; init; }
    [JsonPropertyName("usage"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DecisionUsage? Usage { get; init; }
    [JsonPropertyName("warnings")] public required IReadOnlyList<ExtractionWarning> Warnings { get; init; }
    [JsonPropertyName("providerMetadata"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Dictionary<string, JsonElement>? ProviderMetadata { get; init; }
    [JsonPropertyName("response"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DecisionResponseMetadata? Response { get; init; }
}

public sealed class ExtractionWarning : IJsonOnDeserialized
{
    [JsonPropertyName("type")] public required string Type { get; init; }
    [JsonPropertyName("feature"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Feature { get; init; }
    [JsonPropertyName("details"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Details { get; init; }
    [JsonPropertyName("setting"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Setting { get; init; }
    [JsonPropertyName("message"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Message { get; init; }

    void IJsonOnDeserialized.OnDeserialized()
    {
        if (!(Type switch
        {
            "unsupported" or "compatibility" => Feature != null,
            "deprecated" => Setting != null && Message != null,
            "other" => Message != null,
            _ => false
        })) throw new JsonException("Invalid V4 warning.");
    }
}

[JsonConverter(typeof(ExtractionSourceConverter))]
public abstract class ExtractionSource(string type)
{
    [JsonPropertyName("type")] public string Type { get; } = type;
    [JsonPropertyName("part")] public required int Part { get; init; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class ExtractionTextSource() : ExtractionSource("text")
{
    [JsonPropertyName("start")] public required int Start { get; init; }
    [JsonPropertyName("end")] public required int End { get; init; }
}
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class ExtractionFileSource() : ExtractionSource("file");

public sealed class ExtractionSourceConverter : DecisionVariantJsonConverter<ExtractionSource>
{
    protected override Type GetVariantType(string? type) => type switch
    {
        "text" => typeof(ExtractionTextSource), "file" => typeof(ExtractionFileSource),
        _ => throw new JsonException("Invalid extraction source.")
    };
}

[JsonConverter(typeof(ExtractionAnswerConverter))]
public abstract class ExtractionAnswer(string type)
{
    [JsonPropertyName("type")] public string Type { get; } = type;
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class ExtractionRefusalAnswer() : ExtractionAnswer("refusal");

public abstract class ExtractionValueAnswer(string type) : ExtractionAnswer(type)
{
    [JsonPropertyName("pNull"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public double? PNull { get; init; }
    [JsonPropertyName("confidence"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public double? Confidence { get; init; }
}

public abstract class ExtractionScalarAnswer<T>(string type) : ExtractionValueAnswer(type)
{
    [JsonPropertyName("value"), JsonIgnore(Condition = JsonIgnoreCondition.Never)] public required T Value { get; init; }
    [JsonPropertyName("guess"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public T? Guess { get; init; }
    [JsonPropertyName("source"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public ExtractionSource? Source { get; init; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class ExtractionTextAnswer() : ExtractionScalarAnswer<string?>("text");
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class ExtractionDateAnswer() : ExtractionScalarAnswer<string?>("date");
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class ExtractionTimeAnswer() : ExtractionScalarAnswer<string?>("time");
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class ExtractionDateTimeAnswer() : ExtractionScalarAnswer<string?>("datetime");
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class ExtractionNumberAnswer() : ExtractionScalarAnswer<double?>("number");
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class ExtractionDurationAnswer() : ExtractionScalarAnswer<double?>("duration");

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class ExtractionListItem
{
    [JsonPropertyName("confidence"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public double? Confidence { get; init; }
    [JsonPropertyName("source"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public ExtractionSource? Source { get; init; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class ExtractionListAnswer<T>() : ExtractionValueAnswer("list")
{
    [JsonPropertyName("value"), JsonIgnore(Condition = JsonIgnoreCondition.Never)] public required T[]? Value { get; init; }
    [JsonPropertyName("items"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public ExtractionListItem[]? Items { get; init; }
}

public sealed class ExtractionAnswerConverter : JsonConverter<ExtractionAnswer>
{
    public override ExtractionAnswer Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var document = JsonDocument.ParseValue(ref reader);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("type", out var type) || type.ValueKind != JsonValueKind.String
            || root.EnumerateObject().Any(p => p.Name != "value" && p.Value.ValueKind == JsonValueKind.Null))
            throw new JsonException("Invalid extraction answer.");
        var variant = type.GetString() switch
        {
            "refusal" => typeof(ExtractionRefusalAnswer), "text" => typeof(ExtractionTextAnswer),
            "number" => typeof(ExtractionNumberAnswer), "duration" => typeof(ExtractionDurationAnswer),
            "date" => typeof(ExtractionDateAnswer), "time" => typeof(ExtractionTimeAnswer),
            "datetime" => typeof(ExtractionDateTimeAnswer),
            "list" => root.TryGetProperty("value", out var list) && list.ValueKind == JsonValueKind.Array
                && list.GetArrayLength() > 0 && list[0].ValueKind == JsonValueKind.Number
                ? typeof(ExtractionListAnswer<double>) : typeof(ExtractionListAnswer<string>),
            _ => throw new JsonException("Invalid extraction answer type.")
        };
        return (ExtractionAnswer)root.Deserialize(variant, options)!;
    }

    public override void Write(Utf8JsonWriter writer, ExtractionAnswer value, JsonSerializerOptions options)
        => JsonSerializer.Serialize(writer, value, value.GetType(), options);
}
