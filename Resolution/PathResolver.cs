using Newtonsoft.Json.Linq;

namespace TaxAnnotationRenderer.Resolution;

public static class PathResolver
{
    public static List<JToken> Resolve(JObject data, string path)
    {
        return data.SelectTokens(path).ToList();
    }
}