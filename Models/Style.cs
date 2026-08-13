using System.Text.Json.Serialization;

namespace TaxAnnotationRenderer.Models;

public record Style(
    [property: JsonPropertyName("font")] string? Font = null,
    [property: JsonPropertyName("fontSize")] double? FontSize = null,
    [property: JsonPropertyName("align")] string? Align = null,
    [property: JsonPropertyName("overflow")] string? Overflow = null,
    [property: JsonPropertyName("minFontSize")] double? MinFontSize = null
);