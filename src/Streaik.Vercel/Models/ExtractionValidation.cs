using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Streaik.Vercel.Models;

public static class ExtractionValidation
{
    private const string Clock = @"(?:[01][0-9]|2[0-3]):[0-5][0-9]";
    private static readonly Regex TimePattern = new(@"\A" + Clock + @"(?::[0-5][0-9])?\z");
    private static readonly Regex DateTimePattern = new(@"\A[0-9]{4}-[0-9]{2}-[0-9]{2}T" + Clock
        + @"(?::[0-5][0-9](?:\.[0-9]{1,9})?)?(?:Z|[+-]" + Clock + @")?\z");

    private static bool Date(string value) => DateOnly.TryParseExact(value.StartsWith("0000-", StringComparison.Ordinal)
        ? "2000" + value[4..] : value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);

    public static void Validate(ExtractionRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Model) || request.State is null || request.State.Any(p => p is null)
            || request.Fields is not { Count: > 0 } || request.MaxOutputTokens is <= 0
            || request.ReferenceDate is { } date && !Date(date)
            || request.Reasoning is not (null or "provider-default" or "none" or "minimal" or "low" or "medium" or "high" or "xhigh" or "max")
            || request.ProviderOptions?.Values.Any(v => v.ValueKind != JsonValueKind.Object) == true)
            throw new JsonException("Invalid V4 extraction options.");

        foreach (var part in request.State.OfType<DecisionJsonPart>()) ValidateJson(part.Value);
        foreach (var (id, field) in request.Fields)
        {
            if (field is null or ExtractionPrecisionField { Decimals: < 0 or > 6 }
                or ExtractionDurationField { Unit: not (null or "seconds" or "minutes" or "hours" or "days" or "weeks" or "months" or "years") }
                or ExtractionListField { Items: not ("text" or "number" or "date") }
                or ExtractionListField { Items: not "number", Integer: not null } or ExtractionListField { Items: not "number", Decimals: not null })
                throw new JsonException($"Invalid options for field '{id}'.");
            if (field.Instructions != null) ValidateJson(field.Instructions.Value);
        }
    }

    private static void ValidateJson(JsonElement value)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.Number when !double.IsFinite(value.GetDouble()): throw new JsonException("Non-finite JSON number.");
            case JsonValueKind.Object: foreach (var entry in value.EnumerateObject()) ValidateJson(entry.Value); break;
            case JsonValueKind.Array: foreach (var item in value.EnumerateArray()) ValidateJson(item); break;
        }
    }

    /// <summary>Validate the complete map, including metadata that depends on the originating state.</summary>
    public static void ValidateAnswers(ExtractionRequest request, IReadOnlyDictionary<string, ExtractionAnswer> answers)
    {
        if (answers.Count != request.Fields.Count) throw new JsonException("Expected exactly one answer per extraction field.");
        foreach (var (id, field) in request.Fields)
        {
            if (!answers.TryGetValue(id, out var answer)) throw new JsonException($"Missing answer for '{id}'.");
            if (answer is ExtractionRefusalAnswer) continue;
            if (answer is not ExtractionValueAnswer value || answer.Type != field.Type || !Probability(value.PNull)
                || !Probability(value.Confidence) || !Valid(field, value)) throw new JsonException($"Invalid answer for '{id}'.");
        }

        bool Valid(ExtractionField field, ExtractionValueAnswer answer) => answer switch
        {
            ExtractionScalarAnswer<string?> a => Source(a.Source) && StringValue(field.Type, a.Value) && StringValue(field.Type, a.Guess),
            ExtractionScalarAnswer<double?> a => Source(a.Source) && Number(field, a.Value) && Number(field, a.Guess),
            ExtractionListAnswer<string> a when field is ExtractionListField list => Items(a.Items, a.Value?.Length)
                && (a.Value is null || a.Value.All(x => x != null && StringValue(list.Items, x))),
            ExtractionListAnswer<double> a when field is ExtractionListField { Items: "number" } => Items(a.Items, a.Value?.Length)
                && (a.Value is null || a.Value.All(x => Number(field, x))),
            _ => false
        };

        bool Items(ExtractionListItem[]? items, int? count) => items == null || items.Length == count
            && items.All(i => i != null && Probability(i.Confidence) && Source(i.Source));

        bool Source(ExtractionSource? source) => source == null || (uint)source.Part < request.State.Count
            && (source, request.State[source.Part]) switch
            {
                (ExtractionTextSource s, DecisionTextPart t) => s.Start >= 0 && s.Start < s.End && s.End <= t.Text.Length,
                (ExtractionFileSource, DecisionFilePart) => true,
                _ => false
            };
    }

    private static bool Probability(double? value) => value is null or >= 0 and <= 1;

    private static bool Number(ExtractionField field, double? value) => value is not double n
        || field is ExtractionPrecisionField f && double.IsFinite(n) && (f.Integer != true || Math.Truncate(n) == n)
        && (f.Decimals == null || Math.Round(n, f.Decimals.Value) == n) && (field.Type != "duration" || n >= 0);

    private static bool StringValue(string type, string? value) => value is null || type switch
    {
        "text" => true, "date" => Date(value), "time" => TimePattern.IsMatch(value),
        "datetime" => DateTimePattern.IsMatch(value) && Date(value[..10]), _ => false
    };
}
