using System.Text.Json.Serialization;

namespace TaxAnnotationRenderer.Models;

public record Page(
    [property: JsonPropertyName("pageNumber")] int PageNumber,
    [property: JsonPropertyName("fields")] List<Field> Fields,
    [property: JsonPropertyName("repeatingGroups")] List<RepeatingGroup>? RepeatingGroups
);