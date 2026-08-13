using System.Text.Json.Serialization;

namespace TaxAnnotationRenderer.Models;

public record DateFormat(
    [property: JsonPropertyName("pattern")] string? Pattern = null
);