namespace TaxAnnotationRenderer.Rendering;

public record DrawInstruction(
    string FieldId,
    int Page,
    double X,
    double Y,
    double Width,
    double Height,
    string Text,
    string? Font = null,
    double? FontSize = null,
    string? Alignment = null
);