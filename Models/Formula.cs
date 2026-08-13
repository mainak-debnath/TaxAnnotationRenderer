using System.Text.Json.Serialization;

namespace TaxAnnotationRenderer.Models;

public record Formula(
    [property: JsonPropertyName("expression")] string Expression
);