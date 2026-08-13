using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;

namespace TaxAnnotationRenderer.Resolution;

public static class FormulaEvaluator
{
    private static readonly Regex FormulaToken = new(@"\$\{([^}]+)\}", RegexOptions.Compiled);

    public static double Evaluate(string expression, JObject data)
    {
        var sumMatch = Regex.Match(expression.Trim(), @"^sum\((.+)\)$");
        if (sumMatch.Success)
        {
            var path = sumMatch.Groups[1].Value;
            var values = PathResolver.Resolve(data, path);
            return values.Sum(v => (double)v);
        }

        var substituted = FormulaToken.Replace(expression, match =>
        {
            var values = PathResolver.Resolve(data, match.Groups[1].Value);
            var sum = values.Sum(v => (double)v);
            return sum.ToString(System.Globalization.CultureInfo.InvariantCulture);
        });

        var result = new System.Data.DataTable().Compute(substituted, null);
        return Convert.ToDouble(result);
    }
}