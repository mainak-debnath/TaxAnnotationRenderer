using TaxAnnotationRenderer.Models;
using System.Globalization;

namespace TaxAnnotationRenderer.Formatting;

public static class ValueFormatter
{
    public static string? Format(string fieldType, string? checkboxMark, string? resolvedValue, NumberFormat? numberFormat = null, DateFormat? dateFormat = null)
    {
        if (resolvedValue is null)
            return null;

        switch (fieldType)
        {
            case "date":
                {
                    if (!DateTime.TryParse(resolvedValue, CultureInfo.InvariantCulture,
                            System.Globalization.DateTimeStyles.None, out var parsed))
                    {
                        return resolvedValue; // not parseable -- print as-is rather than fail
                    }

                    var pattern = dateFormat?.Pattern ?? "MM/DD/YYYY";
                    // Spec uses strftime-ish tokens (MM/DD/YYYY); .NET wants MM/dd/yyyy.
                    var netPattern = pattern.Replace("YYYY", "yyyy").Replace("DD", "dd");
                    return parsed.ToString(netPattern, CultureInfo.InvariantCulture);
                }
            case "checkbox":
                {
                    var isChecked = !string.IsNullOrEmpty(resolvedValue) &&
                                    !resolvedValue.Equals("false", StringComparison.OrdinalIgnoreCase) &&
                                    resolvedValue != "0";

                    return isChecked ? (checkboxMark ?? "X") : null;
                }

            case "currency":
            case "number":
                {
                    if (!double.TryParse(
                            resolvedValue,
                            NumberStyles.Float,
                            CultureInfo.InvariantCulture,
                            out var num))
                    {
                        return resolvedValue;
                    }

                    var decimals = numberFormat?.DecimalPlaces ?? 0;
                    var useSeparators = numberFormat?.ThousandsSeparator ?? true;
                    var negativeStyle =
                        numberFormat?.NegativeStyle ?? "parentheses";

                    var formatPattern = useSeparators
                        ? (decimals > 0
                            ? $"#,##0.{new string('0', decimals)}"
                            : "#,##0")
                        : (decimals > 0
                            ? $"0.{new string('0', decimals)}"
                            : "0");

                    var absValue = Math.Abs(num).ToString(
                        formatPattern,
                        CultureInfo.InvariantCulture);

                    var formatted = num < 0
                        ? negativeStyle == "parentheses"
                            ? $"({absValue})"
                            : $"-{absValue}"
                        : absValue;

                    if (fieldType == "currency" &&
                        numberFormat?.CurrencySymbol == true)
                    {
                        formatted = $"${formatted}";
                    }

                    return formatted;
                }

            default:
                return resolvedValue;
        }
    }
}