using System.Buffers.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Streaik.Vercel.Models;

public sealed class DecisionInputJsonConverter : JsonConverter<DecisionInput>
{
    public override DecisionInput Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var document = JsonDocument.ParseValue(ref reader);
        if (document.RootElement.ValueKind is not (JsonValueKind.String or JsonValueKind.Object or JsonValueKind.Array))
            throw new JsonException("Decision input must be a string, JSON object, or JSON array.");

        return new(document.RootElement);
    }

    public override void Write(Utf8JsonWriter writer, DecisionInput value, JsonSerializerOptions options)
        => value.Value.WriteTo(writer);
}

/// <summary>Preserves the distinction between omitted and explicitly null boolean criteria.</summary>
public sealed class DecisionBooleanCriteriaJsonConverter : JsonConverter<DecisionBooleanCriteria>
{
    public override DecisionBooleanCriteria Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var document = JsonDocument.ParseValue(ref reader);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
            throw new JsonException("Decision boolean criteria must be an object.");
        if (root.EnumerateObject().Any(p => p.Name is not ("true" or "false")))
            throw new JsonException("Decision boolean criteria only accepts 'true' and 'false'.");

        var result = new DecisionBooleanCriteria();
        if (root.TryGetProperty("true", out var trueValue))
            result.True = trueValue.Deserialize<DecisionInput>(options);
        if (root.TryGetProperty("false", out var falseValue))
            result.False = falseValue.Deserialize<DecisionInput>(options);
        return result;
    }

    public override void Write(Utf8JsonWriter writer, DecisionBooleanCriteria value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        if (value.HasTrue)
        {
            writer.WritePropertyName("true");
            JsonSerializer.Serialize(writer, value.True, options);
        }
        if (value.HasFalse)
        {
            writer.WritePropertyName("false");
            JsonSerializer.Serialize(writer, value.False, options);
        }
        writer.WriteEndObject();
    }
}

/// <summary>Reads the discriminator anywhere in the object without changing host-wide JSON settings.</summary>
public abstract class DecisionVariantJsonConverter<T> : JsonConverter<T>
{
    protected abstract Type GetVariantType(string? type);
    protected virtual void Validate(T value) { }

    public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var document = JsonDocument.ParseValue(ref reader);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty("type", out var discriminator)
            || discriminator.ValueKind != JsonValueKind.String)
            throw new JsonException("A decision variant requires a string 'type' discriminator.");

        var value = (T)(root.Deserialize(GetVariantType(discriminator.GetString()), options)
            ?? throw new JsonException("Decision variant cannot be null."));
        Validate(value);
        return value;
    }

    public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
        => JsonSerializer.Serialize(writer, value, value!.GetType(), options);
}

public sealed class DecisionStatePartJsonConverter : DecisionVariantJsonConverter<DecisionStatePart>
{
    protected override Type GetVariantType(string? type) => type switch
    {
        "text" => typeof(DecisionTextPart),
        "file" => typeof(DecisionFilePart),
        "json" => typeof(DecisionJsonPart),
        _ => throw new JsonException($"Unsupported decision state part type '{type}'.")
    };

    protected override void Validate(DecisionStatePart value)
    {
        if (value is DecisionTextPart { Text: null } or DecisionFilePart { MediaType: null } or DecisionFilePart { Data: null })
            throw new JsonException("Required decision state part fields cannot be null.");
        var options = value switch { DecisionTextPart text => text.ProviderOptions, DecisionFilePart file => file.ProviderOptions, _ => null };
        if (options?.Values.Any(option => option.ValueKind != JsonValueKind.Object) == true)
            throw new JsonException("Decision part providerOptions must be an object of provider option objects.");
    }
}

public sealed class DecisionFileDataJsonConverter : DecisionVariantJsonConverter<DecisionFileData>
{
    protected override Type GetVariantType(string? type) => type switch
    {
        "data" => typeof(DecisionFileBytes),
        "url" => typeof(DecisionFileUrl),
        "reference" => typeof(DecisionFileReference),
        "text" => typeof(DecisionFileText),
        _ => throw new JsonException($"Unsupported decision file data type '{type}'.")
    };

    protected override void Validate(DecisionFileData value)
    {
        if (value is DecisionFileText { Text: null }
            or DecisionFileUrl { Url: not { IsAbsoluteUri: true } }
            or DecisionFileReference { Reference: null }
            || value is DecisionFileBytes bytes && (bytes.Data is null || !Base64.IsValid(bytes.Data))
            || value is DecisionFileReference reference && (reference.Reference.ContainsKey("type") || reference.Reference.Values.Any(id => id is null)))
            throw new JsonException("Invalid decision file data.");
    }
}

public sealed class DecisionQuestionJsonConverter : DecisionVariantJsonConverter<DecisionQuestion>
{
    protected override Type GetVariantType(string? type) => type switch
    {
        "choice" => typeof(DecisionChoiceQuestion),
        "score" => typeof(DecisionScoreQuestion),
        "boolean" => typeof(DecisionBooleanQuestion),
        "box" => typeof(DecisionBoxQuestion),
        _ => throw new JsonException($"Unsupported decision question type '{type}'.")
    };
}

public sealed class DecisionAnswerJsonConverter : DecisionVariantJsonConverter<DecisionAnswer>
{
    protected override Type GetVariantType(string? type) => type switch
    {
        "choice" => typeof(DecisionChoiceAnswer),
        "score" => typeof(DecisionScoreAnswer),
        "boolean" => typeof(DecisionBooleanAnswer),
        "box" => typeof(DecisionBoxAnswer),
        "refusal" => typeof(DecisionRefusalAnswer),
        _ => throw new JsonException($"Unsupported decision answer type '{type}'.")
    };
}
