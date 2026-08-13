using System.Text.Json.Serialization;

namespace TaxAnnotationRenderer.Models;

public record Segment(
    [property: JsonPropertyName("position")] Position Position,
    [property: JsonPropertyName("charIndex")] int CharIndex
);