using System.Text.Json.Serialization;

namespace TaxAnnotationRenderer.Models;

public record RowTemplate(
    [property: JsonPropertyName("fields")] List<Field> Fields
);