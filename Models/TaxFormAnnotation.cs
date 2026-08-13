using System.Text.Json.Serialization;

namespace TaxAnnotationRenderer.Models;

public record TaxFormAnnotation(
    [property: JsonPropertyName("formId")] string FormId,
    [property: JsonPropertyName("taxYear")] int TaxYear,
    [property: JsonPropertyName("formulas")] Dictionary<string, Formula>? Formulas,
    [property: JsonPropertyName("pages")] List<Page> Pages
);