# Tax Form Annotation Spec

A data structure for annotating U.S. tax form fields/boxes — positioning,
formatting, and how to reference a value from deeply nested taxpayer data —
plus a working .NET reference implementation that resolves a real annotation
file against real taxpayer data and overlays the results onto an actual
Form 1040 PDF.

## Where to look

| File / folder | What it is |
|---|---|
| `SPEC.md` | The full specification and design writeup — read this first. |
| `annotation.schema.json` | The formal spec, as a validatable JSON Schema (draft 2020-12). |
| `TaxAnnotationRenderer/` | .NET 8 console app implementing the spec end-to-end. |
| `TaxAnnotationRenderer/Data/example-1040-annotation.json` | Worked example — every field type/mechanic in the schema exercised at least once. |
| `TaxAnnotationRenderer/Data/sample-taxpayer-data.json` | Example deeply-nested taxpayer dataset the example annotation binds against. |
| `TaxAnnotationRenderer/Data/f1040.pdf` | The real source PDF the example is overlaid onto. |
| `VIDEO_SCRIPT.md` | Walkthrough script/notes (supporting material, not a deliverable itself). |

## What it does

1. Loads `example-1040-annotation.json` and deserializes it into typed C#
   models matching `annotation.schema.json`.
2. Loads `sample-taxpayer-data.json` as a queryable JSON document.
3. For every field, resolves its value — via a direct JSONPath lookup, an
   aggregation over multiple matches (e.g. summing several W-2s), or a
   named formula — then applies its formatting (currency, date, checkbox)
   and its visibility condition.
4. Expands `repeatingGroups` (e.g. the dependents table) into one row of
   fields per array item, offsetting each row's position.
5. Opens the real `f1040.pdf`, draws every resolved value at its correct
   position using PdfSharpCore, and saves `output.pdf`.

## Prerequisites

- .NET 8 SDK or later — https://dotnet.microsoft.com/download
  Verify with:
  ```bash
  dotnet --version
  ```

No other setup is required. NuGet dependencies (`Newtonsoft.Json`,
`PdfSharpCore`) are declared in `TaxAnnotationRenderer.csproj` and restore
automatically on first build — nothing to install manually.

## Running it

```bash
cd TaxAnnotationRenderer
dotnet run
```

This prints every resolved field to the console (field id, page, position,
resolved value) and writes `output.pdf` in the project's output directory —
the real Form 1040 with the example taxpayer's data stamped onto it.

## Project structure

```
TaxAnnotationRenderer/
├── Program.cs                  // entry point: load files, render, write PDF
├── Models/                     // one file per type, mirrors annotation.schema.json
├── Resolution/                 // JSONPath resolution, aggregation, formulas, visibility
├── Formatting/                 // turns resolved values into display strings
├── Rendering/
│   ├── AnnotationRenderer.cs   // annotation + data -> List<DrawInstruction>
│   ├── PdfWriter.cs            // DrawInstruction list -> stamped PDF (PdfSharpCore)
│   └── GridOverlay.cs          // debugging aid: draws a coordinate grid on a source PDF
└── Data/
```

## Notes on scope

The example annotation is intentionally not a full transcription of every
box on a real 1040 — it's built to exercise every mechanic the schema
supports (direct path lookups, cross-array aggregation, named formulas,
segmented multi-box fields, conditional visibility, and repeating groups)
at least once. Box coordinates were calibrated against the real source PDF
using `GridOverlay.cs` and are approximate rather than pixel-perfect. See
`SPEC.md` §9–11 for the full discussion of scope, known gaps, and possible
future enhancements.KV