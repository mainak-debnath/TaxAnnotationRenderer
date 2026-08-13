using System.Text.Json.Serialization;

namespace TaxAnnotationRenderer.Models;

public record NumberFormat(
    [property: JsonPropertyName("decimalPlaces")] int? DecimalPlaces = null,
    [property: JsonPropertyName("thousandsSeparator")] bool? ThousandsSeparator = null,
    [property: JsonPropertyName("negativeStyle")] string? NegativeStyle = null,
    [property: JsonPropertyName("currencySymbol")] bool? CurrencySymbol = null
);