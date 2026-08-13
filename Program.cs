using System.Text.Json;
using Newtonsoft.Json.Linq;
using TaxAnnotationRenderer.Models;
using TaxAnnotationRenderer.Rendering;

string sourceTemplate = "Data/f1040.pdf";

// 1. (Optional) Run once to generate a grid map to inspect coordinates
//GridOverlay.Generate(sourceTemplate, "grid-map.pdf");

// 2. Load Annotation and Taxpayer Data
var annotationJson = File.ReadAllText("Data/example-1040-annotation.json");
var annotation = JsonSerializer.Deserialize<TaxFormAnnotation>(annotationJson)!;

var dataJson = File.ReadAllText("Data/sample-taxpayer-data.json");
var taxpayerData = JObject.Parse(dataJson);

// 3. Resolve Instructions
var instructions = AnnotationRenderer.Render(annotation, taxpayerData);

Console.WriteLine($"\nResolved {instructions.Count} instructions:");
foreach (var instr in instructions)
{
    Console.WriteLine($"  [Page {instr.Page}] {instr.FieldId,-30} @ ({instr.X,5:F1}, {instr.Y,5:F1}) => \"{instr.Text}\"");
}

// 4. Render Final PDF (Clean output, drawDebugBoxes = false)
string outputPath = "f1040-filled.pdf";
PdfWriter.Write(annotation, instructions, sourceTemplate, outputPath, drawDebugBoxes: false);

Console.WriteLine($"\nSuccessfully generated: {outputPath}");