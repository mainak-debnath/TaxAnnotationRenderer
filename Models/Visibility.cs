using System.Text.Json;
using System.Text.Json.Serialization;

namespace TaxAnnotationRenderer.Models;

public record Visibility(
    [property: JsonPropertyName("path")] string Path,
    [property: JsonPropertyName("equals")] JsonElement? EqualsValue = null
);