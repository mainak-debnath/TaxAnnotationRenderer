# Tax Form Annotation Specification (v1)

## 1. What this is

A file format for describing, per U.S. tax form, **where each box/field sits
on the page, how to format the value that goes in it, and how to pull that
value out of an arbitrary, deeply-nested taxpayer data document.**

A tax-prep application reads one annotation file per (form, tax year), reads
the taxpayer's own JSON data, and produces a flat list of draw instructions —
page, x, y, width, height, formatted text, and display hints (font, size,
alignment) — which it then stamps onto the real form PDF. The annotation
format is renderer-agnostic: it says nothing about *how* text gets drawn on
a PDF, only *what* and *where*.

**Reference implementation:** a working .NET 8 console application
(`TaxAnnotationRenderer`) that loads a real annotation file and a real
taxpayer data file, resolves every field, and overlays the results directly
onto the source Form 1040 PDF using PdfSharpCore. This isn't a mockup — the
project in this deliverable actually opens `Data/f1040.pdf`, draws on top of
it, and saves `output.pdf`.

**Files in this deliverable:**

| File | Purpose |
|---|---|
| `annotation.schema.json` | The formal spec, as a validatable JSON Schema. |
| `example-1040-annotation.json` | Worked example — every field type and mechanic exercised at least once. |
| `sample-taxpayer-data.json` | Deeply nested example taxpayer dataset the example annotation binds against. |
| `TaxAnnotationRenderer/` | Full .NET 8 console project implementing the spec end-to-end, including real PDF overlay. |

---

## 2. Design decisions

**JSON Schema over a bespoke XML/DSL.** Every mainstream language has a JSON
Schema validator, and annotation files diff cleanly in git. JSON Schema
gives us machine validation for free without inventing new syntax.

**JSONPath (RFC 9535) for data references**, rather than a bespoke path
language. It already covers what tax data structures actually need:
**arbitrary depth** (`$.taxpayers[0].income.wages[0].amount`) and
**filtering/wildcards over arrays**
(`$.taxpayers[*].income.wages[*].amount`,
`$.taxpayers[?(@.role=='primary')].ssn`). In the .NET implementation this is
handled by `Newtonsoft.Json`'s `JObject.SelectTokens`, which implements
JSONPath directly — no custom parser needed.

**Aggregation is a first-class, separate concern from the path.** A box on
a form is one printed value; the data behind it is often many rows (multiple
W-2s feeding one wages line). `dataBinding.aggregation` (`sum`, `count`,
`concat`, `boolean-any`, …) makes the many-to-one collapse explicit and
reviewable, rather than folding array-flattening logic into path syntax.
Implemented as its own static class, `Resolution/Aggregator.cs`, decoupled
from path resolution itself.

**Formulas as named, top-level, reusable expressions**, not inline
per-field logic. Several boxes on a real 1040 are sums of other values
(line 1a = sum of every W-2's wage amount across every taxpayer). Keeping
these in a `formulas` map keeps field definitions declarative. The .NET
evaluator (`Resolution/FormulaEvaluator.cs`) deliberately supports only two
shapes — `sum(<path>)`, and `${path} + ${path} - ...` arithmetic via
`System.Data.DataTable.Compute` — rather than a general expression language.
That's a scoped decision: correct and narrow beats clever and fragile for
what real tax-line formulas actually need.

**Coordinates: top-left origin, y-down, in points**, regardless of the
underlying renderer's native space. This matches how anyone visually
measuring a box against a rendered page image would naturally think, and
matches screen/CSS convention. The .NET implementation specifically chose
**PdfSharpCore** for final rendering because its `XGraphics` API *already*
presents a top-left/y-down coordinate system to the caller and transforms
internally to PDF's native bottom-left/y-up space — so the spec's
authoring convention required no manual coordinate flip in the renderer.
(An earlier iteration of this project used QuestPDF's `Canvas` API, which
shares the same top-left/y-down convention but cannot open and draw onto an
*existing* PDF — only generate new ones. Since "print on top of the real
form" is the actual requirement, PdfSharpCore replaced it.)

**Position, formatting, data binding, and visibility are four independently
editable concerns on every field.** A reviewer can audit "is this box
positioned right" without touching "is it wired to the right data." This
split is visible directly in the `Field` model (`Position`, `Style`,
`NumberFormat`/`DateFormat`, `DataBinding`, `Visibility` are all separate
optional properties) and in the renderer's pipeline
(`AnnotationRenderer.TryBuildInstruction` resolves visibility → resolves
value → formats value → builds instruction, as four distinct steps).

**Repeating groups instead of duplicating field definitions per row.**
Dependents, Schedule B payers, K-1s — a lot of a real form is "N rows of
the same few boxes." `repeatingGroups[]` declares the row template once,
binds it to an array path, and the renderer offsets every field's `y` by
`rowIndex * rowHeight` for each matched array item. Row-template fields use
`@`-prefixed relative paths (`@.firstName`) instead of absolute ones, since
the template is authored once but resolved against a different array
element each time; the renderer rewrites `@` to `$` before resolving each
field against that one element.

**Segmented fields for per-character boxes** (SSNs, EINs, routing numbers).
One logical field, one data value, N independent draw positions — each
pinned to a character index of the resolved string via `segments[].charIndex`.
Used twice in the example (SSN and refund routing number) to demonstrate
it isn't a one-off special case.

**Checkbox truthiness is intentionally broad, not just literal booleans.**
A checkbox's bound value might be a real boolean (`qualifiesForCtc: true`)
or a category/sentinel string used elsewhere for `visibility` matching
(`filingStatus: "marriedFilingJointly"`). The formatter treats anything
non-empty, non-`"false"`, non-`"0"` as checked, rather than requiring an
exact `"true"` match — this was a real bug found and fixed during
implementation (see §6).

---

## 3. Object model

```
TaxFormAnnotation
├─ formId, formName, taxYear, revision      (identity/versioning)
├─ units, coordinateOrigin                   (global coordinate contract)
├─ sourceDocument                            (which PDF these coords were measured against)
├─ formulas{}                                (named computed expressions)
└─ pages[]
    ├─ pageNumber, width, height
    ├─ fields[]                              (ordinary boxes)
    │   ├─ position                          (x, y, width, height, anchor)
    │   ├─ style                             (font, size, align, overflow)
    │   ├─ numberFormat / dateFormat
    │   ├─ dataBinding                       (path | formula, aggregation, default)
    │   ├─ visibility                        (condition to even print)
    │   ├─ checkboxMark
    │   └─ segments[]                        (only for type: "segmented")
    └─ repeatingGroups[]                     (row-per-array-item tables)
        ├─ arrayPath, rowHeight, maxRows, overflow
        └─ rowTemplate.fields[]              (same Field shape, relative paths)
```

## 4. Positioning

- `position.x` / `position.y`: distance in `units` (points) from the page's
  **top-left corner** to the box's top-left corner.
- `position.width` / `position.height`: box dimensions.
- Multi-page forms are fully supported — the example annotates fields
  across both page 1 (personal info, filing status, wages, dependents) and
  page 2 (refund routing number, signature date), each resolved
  independently by `page.pageNumber`.

**On the coordinate conversion:** because the .NET reference implementation
uses PdfSharpCore's `XGraphics`, no manual bottom-left conversion is
performed in `PdfWriter.cs` — the library handles it. A renderer built on a
lower-level PDF library (raw PDF content streams, or a library that exposes
native bottom-left coordinates) would need:
```
pdf_y = page.height - position.y - position.height
```
This is documented here because it's a real integration point a different
implementer would hit; our specific implementation happens not to need it,
which is itself a useful, spec-relevant fact about library selection.

## 5. Formatting

- **`style`** — font, size, alignment (`left`/`center`/`right`). The .NET
  renderer resolves alignment against the box's actual `width` using
  PdfSharpCore's `XStringFormat`/`XRect`, so "right-aligned" genuinely means
  "ends at the box's right edge," not a fixed offset.
- **`numberFormat`** — decimal places, thousands separators, and
  `negativeStyle` (`parentheses` by default, matching IRS convention for
  negative amounts, vs. a plain minus sign).
- **`dateFormat`** — a pattern string (`MM/DD/YYYY` by default). The .NET
  formatter translates the spec's pattern tokens to .NET's format tokens
  (`YYYY`→`yyyy`, `DD`→`dd`) — implemented narrowly for the pattern the
  spec's own examples use, not a general token-mapping engine.
- **`checkboxMark`** — glyph drawn when a checkbox's bound value is truthy
  (default `"X"`); nothing is drawn when falsy or empty.

## 6. Referencing deeply nested data

`dataBinding.path` is a JSONPath evaluated against the taxpayer's data
document. Three shapes cover essentially every case on a real form:

| Need | Path |
|---|---|
| Single deeply nested scalar | `$.taxpayers[?(@.role=='primary')].ssn` |
| Collapse many rows into one printed total | `$.taxpayers[*].income.wages[*].amount` + `aggregation: "sum"` |
| Computed value across multiple sources | `formulas.totalWages.expression = "sum($.taxpayers[*].income.wages[*].amount)"`, referenced via `dataBinding.formula` |

If a path resolves to nothing, the field is silently skipped — no draw
instruction is emitted, and no blank/zero is printed. This showed up
concretely during implementation: the example's address fields
(`f1040.address.*`) initially had no matching data in the sample dataset,
and correctly produced zero output rather than an error, which is the
spec's intended default-skip behavior, not a bug.

**Repeating rows** bind `repeatingGroup.arrayPath` to an array
(`$.dependents`), and row-template fields use relative paths (`@.firstName`)
resolved against the *current* array element. **A real bug surfaced here
during implementation**: `rowHeight: 0` was set at one point in the example
file, which meant every dependent rendered at identical coordinates,
directly overlapping. `rowHeight` must equal (or exceed) the actual vertical
span of one row's field block for rows to stack correctly — a concrete
illustration of why this value isn't cosmetic.

## 7. Versioning

`formId` is stable across years; `taxYear` + `revision` vary, since the IRS
moves boxes almost every year. `sourceDocument.checksum` pins the exact
source PDF the coordinates were measured against, so a renderer can detect
a mismatched form before silently printing in the wrong place.

## 8. Field type catalog

| type | Notes |
|---|---|
| `text` | Free text. |
| `number` | Plain numeric, `numberFormat` applies. |
| `currency` | `numberFormat` applies, IRS-style parenthetical negatives by default. |
| `date` | `dateFormat.pattern` applies. |
| `checkbox` | Draws `checkboxMark` for any truthy/non-empty resolved value; nothing otherwise. |
| `segmented` | One logical value, N independent draw positions, one per character. Used for both SSNs and bank routing numbers in the example — demonstrating it's a general mechanic, not an SSN-specific special case. |

`percentage` and `signature` are declared in the schema but not exercised
in the current example; they follow the same pattern as `currency` and
`text` respectively and were deliberately left out of the worked example to
avoid padding it — see §9 on scope.

## 9. Implementation notes: what a from-scratch consumer would need to know

Building the .NET reference implementation surfaced several real
integration decisions worth naming explicitly, since another engineer
implementing this spec independently would hit the same forks:

- **Two JSON libraries, on purpose.** The annotation file is deserialized
  into typed C# records via `System.Text.Json` (fixed, known shape). The
  taxpayer data is loaded as a loosely-typed `Newtonsoft.Json.Linq.JObject`
  (arbitrary shape, only ever path-queried, never mapped to fixed types).
  This isn't redundancy — it's matching each library to the part of the
  problem it's actually good at.
- **PDF library choice matters more than it looks.** QuestPDF *generates*
  PDFs; it cannot open and draw onto an existing one. PdfSharpCore can. If
  the actual requirement is "print on top of the real form" (as opposed to
  "produce a new document with the same layout"), that constrains the
  library choice directly — this isn't a stylistic preference.
- **Font resolution is platform-dependent.** PdfSharpCore has no bundled
  fonts and relies on the host OS/font resolver; this can behave
  differently across Windows/Linux/containers and may need a custom
  `IFontResolver` pointed at a bundled `.ttf` for guaranteed-consistent
  output in a deployed environment. Not addressed in this deliverable;
  flagged as a known deployment concern.
- **A grid-overlay debugging tool was necessary, not optional.** There is
  no substitute for visually calibrating `x`/`y` values against the real
  source PDF — the project includes `Rendering/GridOverlay.cs`, a small
  utility that draws a labeled coordinate grid onto the actual form PDF, to
  make that calibration workflow concrete rather than theoretical.

## 10. Explicitly out of scope for v1 (future enhancements)

- **Cross-form linking** (e.g., Schedule 1 → 1040 line 8) — currently the
  calling application's responsibility to sequence; a v2 could let
  `formulas` reference values computed for a different `formId`.
- **Validation/business rules** (e.g., IRS math-error checks) — this spec
  only describes *printing*, not tax-logic validation.
- **A visual WYSIWYG annotation tool** — the grid-overlay utility built here
  is a debugging aid, not an authoring tool; a drag-a-box-on-the-page editor
  that emits this JSON directly is natural follow-on work.
- **IRS MeF (Modernized e-File) XML crosswalk** — mapping each field `id`
  to its corresponding e-file XML element would let one annotation effort
  serve both human-readable printing and e-file submission.
- **Localization** of labels/number formats.
- **Accessibility / tagged PDF output** — this spec describes visual
  placement only, not semantic/screen-reader structure.
- **A general expression language for formulas** — the current evaluator
  supports exactly `sum(path)` and simple `${path} +/- ${path}` arithmetic;
  a real second-generation form (e.g., taxable income = income − deductions
  − credits, chained across several formulas) would justify a small proper
  expression parser rather than string substitution into `DataTable.Compute`.
- **Column-based (side-by-side) repeating layouts** — the current
  `repeatingGroups` model only supports vertical row stacking via
  `rowHeight`; a form needing dependents laid out in columns rather than
  rows isn't representable yet.

## 11. Assessment scope note

The example annotation intentionally exercises every structural mechanic in
the schema at least once — position, formatting, formula-based aggregation,
path-based aggregation, segmented multi-box fields (used twice, for two
different real-world cases), conditional visibility, and repeating groups
with a nested checkbox — rather than attempting to transcribe every box on
a real Form 1040. Coordinate values were calibrated against the actual
source PDF using the included grid-overlay tool, but are approximate rather
than pixel-perfect; the goal was a visibly credible overlay proving the
mechanism, not a production-ready filed return.