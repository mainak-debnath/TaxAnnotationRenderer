using System.Text.Json;
using Newtonsoft.Json.Linq;
using TaxAnnotationRenderer.Models;

namespace TaxAnnotationRenderer.Resolution;

public static class VisibilityEvaluator
{
    public static bool IsVisible(Visibility? condition, JObject data)
    {
        if (condition is null) return true;
        if (string.IsNullOrEmpty(condition.Path)) return false;

        var matches = PathResolver.Resolve(data, condition.Path);
        if (matches.Count == 0) return false;

        // 1. If "equals" is defined, unwrap JsonElement and perform exact token comparison
        if (condition.EqualsValue is { } equalsVal && equalsVal.ValueKind != JsonValueKind.Undefined)
        {
            var expected = JToken.Parse(equalsVal.GetRawText());
            return JToken.DeepEquals(matches[0], expected);
        }

        // 2. Otherwise (no "equals" key specified in JSON) -> plain truthy check
        var token = matches[0];
        return token.Type switch
        {
            JTokenType.Null => false,
            JTokenType.Boolean => token.Value<bool>(),
            JTokenType.String => !string.IsNullOrEmpty(token.Value<string>()),
            _ => true
        };
    }
}