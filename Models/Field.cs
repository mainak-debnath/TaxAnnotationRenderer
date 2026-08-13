using System.Text.Json;
using System.Text.Json.Serialization;

namespace TaxAnnotationRenderer.Models;

public record Field(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("position")] Position Position,
    [property: JsonPropertyName("dataBinding")] DataBinding? DataBinding = null,
    [property: JsonPropertyName("checkboxMark")] string? CheckboxMark = null,
    [property: JsonPropertyName("style")] Style? Style = null,
    [property: JsonPropertyName("numberFormat")] NumberFormat? NumberFormat = null,
    [property: JsonPropertyName("visibility")] Visibility? Visibility = null,
    [property: JsonPropertyName("segments")] List<Segment>? Segments = null,
    [property: JsonPropertyName("dateFormat")] DateFormat? DateFormat = null
);