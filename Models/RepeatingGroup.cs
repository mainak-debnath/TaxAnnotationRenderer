using System.Text.Json.Serialization;

namespace TaxAnnotationRenderer.Models;

public record RepeatingGroup(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("arrayPath")] string ArrayPath,
    [property: JsonPropertyName("rowHeight")] double RowHeight,
    [property: JsonPropertyName("maxRows")] int MaxRows,
    [property: JsonPropertyName("rowTemplate")] RowTemplate RowTemplate,
    [property: JsonPropertyName("columnWidth")] double? ColumnWidth = null
);