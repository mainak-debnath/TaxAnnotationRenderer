using Newtonsoft.Json.Linq;
using TaxAnnotationRenderer.Models;
using TaxAnnotationRenderer.Resolution;
using TaxAnnotationRenderer.Formatting;

namespace TaxAnnotationRenderer.Rendering;

public static class AnnotationRenderer
{
    public static List<DrawInstruction> Render(TaxFormAnnotation annotation, JObject taxpayerData)
    {
        var instructions = new List<DrawInstruction>();
        var formulas = annotation.Formulas ?? [];

        foreach (var page in annotation.Pages)
        {
            foreach (var field in page.Fields)
            {
                instructions.AddRange(TryBuildInstruction(field, taxpayerData, formulas, page.PageNumber, yOffset: 0));
            }

            foreach (var group in page.RepeatingGroups ?? [])
                instructions.AddRange(RenderRepeatingGroup(page.PageNumber, group, taxpayerData, formulas));
        }

        return instructions;
    }

    // Only depends on what it actually needs: a field, the data to resolve
    // against, and the formulas dictionary (empty for row-template fields,
    // since rows never use formulas in the current spec examples).
    private static List<DrawInstruction> TryBuildInstruction(
        Field field, JObject dataContext, Dictionary<string, Formula> formulas,
        int pageNumber, double yOffset)
    {
        var results = new List<DrawInstruction>();

        // 1. Check Visibility Condition
        if (!VisibilityEvaluator.IsVisible(field.Visibility, dataContext))
            return results;

        // 2. Resolve Value
        var resolved = ResolveFieldValue(field, dataContext, formulas);

        // 3. Format Value
        var formatted = ValueFormatter.Format(field.Type, field.CheckboxMark, resolved, field.NumberFormat, field.DateFormat);
        if (formatted is null) return results;

        // 4. Build Instructions (Segmented vs Standard)
        if (field.Type == "segmented" && field.Segments is not null)
        {
            foreach (var seg in field.Segments)
            {
                var charToPrint = seg.CharIndex < formatted.Length ? formatted[seg.CharIndex].ToString() : "";
                if (!string.IsNullOrEmpty(charToPrint))
                {
                    results.Add(new DrawInstruction(
                        FieldId: $"{field.Id}[{seg.CharIndex}]",
                        Page: pageNumber,
                        X: seg.Position.X,
                        Y: seg.Position.Y + yOffset,
                        Width: seg.Position.Width,
                        Height: seg.Position.Height,
                        Text: charToPrint,
                        Font: field.Style?.Font,
                        FontSize: field.Style?.FontSize,
                        Alignment: field.Style?.Align
                    ));
                }
            }
        }
        else
        {
            results.Add(new DrawInstruction(
                FieldId: field.Id,
                Page: pageNumber,
                X: field.Position.X,
                Y: field.Position.Y + yOffset,
                Width: field.Position.Width,
                Height: field.Position.Height,
                Text: formatted,
                Font: field.Style?.Font,
                FontSize: field.Style?.FontSize,
                Alignment: field.Style?.Align
            ));
        }

        return results;
    }

    private static string? ResolveFieldValue(
        Field field, JObject dataContext, Dictionary<string, Formula> formulas)
    {
        if (field.DataBinding?.Formula is not null)
        {
            var formula = formulas[field.DataBinding.Formula];
            return FormulaEvaluator.Evaluate(formula.Expression, dataContext).ToString("0.##");
        }

        if (field.DataBinding?.Path is not null)
        {
            var matches = PathResolver.Resolve(dataContext, field.DataBinding.Path);
            return Aggregator.Aggregate(matches, field.DataBinding.Aggregation);
        }

        return null;
    }

    private static List<DrawInstruction> RenderRepeatingGroup(
    int pageNumber,
    RepeatingGroup group,
    JObject taxpayerData,
    Dictionary<string, Formula> formulas)
    {
        var results = new List<DrawInstruction>();
        var arrayMatches = PathResolver.Resolve(taxpayerData, group.ArrayPath);

        var items = arrayMatches.Count == 1 && arrayMatches[0].Type == JTokenType.Array
            ? arrayMatches[0].Children().ToList()
            : arrayMatches;

        var rowsToRender = Math.Min(items.Count, group.MaxRows);

        for (int rowIndex = 0; rowIndex < rowsToRender; rowIndex++)
        {
            var item = (JObject)items[rowIndex];

            // Calculate both Y (row) and X (column) offsets
            var yOffset = rowIndex * group.RowHeight;
            var xOffset = rowIndex * (group.ColumnWidth ?? 0);

            foreach (var field in group.RowTemplate.Fields)
            {
                var relativeField = field;

                if (field.DataBinding?.Path is not null)
                {
                    relativeField = field with
                    {
                        DataBinding = field.DataBinding with
                        {
                            Path = field.DataBinding.Path.Replace("@", "$")
                        }
                    };
                }

                // Apply X and Y offsets to position
                relativeField = relativeField with
                {
                    Position = relativeField.Position with
                    {
                        X = relativeField.Position.X + xOffset,
                        Y = relativeField.Position.Y + yOffset
                    }
                };

                results.AddRange(TryBuildInstruction(relativeField, item, formulas, pageNumber, 0));
            }
        }

        return results;
    }
}