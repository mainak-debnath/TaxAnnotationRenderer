using Newtonsoft.Json.Linq;

namespace TaxAnnotationRenderer.Resolution;

public static class Aggregator
{
    public static string? Aggregate(List<JToken> values, string? aggregation)
    {
        if (values.Count == 0) return null;

        return aggregation switch
        {
            null or "none" => values[0].ToString(),
            "sum" => values.Sum(v => (double)v).ToString("0.##"),
            "count" => values.Count.ToString(),
            "first" => values[0].ToString(),
            "last" => values[^1].ToString(),
            "min" => values.Min(v => (double)v).ToString("0.##"),
            "max" => values.Max(v => (double)v).ToString("0.##"),
            "concat" => string.Join(", ", values.Select(v => v.ToString())),
            "boolean-any" => values.Any(v => v.Value<bool>()).ToString(),
            "boolean-all" => values.All(v => v.Value<bool>()).ToString(),
            _ => throw new NotSupportedException($"Unknown aggregation '{aggregation}'")
        };
    }
}