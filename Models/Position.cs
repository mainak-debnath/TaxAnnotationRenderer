using System.Text.Json.Serialization;

namespace TaxAnnotationRenderer.Models;

public record Position(
    [property: JsonPropertyName("x")] double X,
    [property: JsonPropertyName("y")] double Y,
    [property: JsonPropertyName("width")] double Width,
    [property: JsonPropertyName("height")] double Height
);