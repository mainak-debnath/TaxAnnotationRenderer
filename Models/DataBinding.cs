using System.Text.Json.Serialization;

namespace TaxAnnotationRenderer.Models;

public record DataBinding(
    [property: JsonPropertyName("path")] string? Path,
    [property: JsonPropertyName("formula")] string? Formula,
    [property: JsonPropertyName("aggregation")] string? Aggregation
);