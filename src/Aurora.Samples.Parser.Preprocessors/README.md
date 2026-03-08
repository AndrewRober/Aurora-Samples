# Aurora.Samples.Parser.Preprocessors

Public-safe `.NET 8` console sample that demonstrates small preprocessing workflows inspired by Aurora parser usage without copying the internal Compliance Editor implementation.

## Included workflows

- `batch`: combine transactions from one file or a folder into fixed-size batches
- `split-sort`: split to one transaction per file, sort deterministically, and route compliant vs non-compliant outputs
- `split-loop`: split claim loop `2300` content into smaller files when loop-level processing is needed

## Sample input

Synthetic X12 files live in [`SampleData`](C:\Users\Administrator\source\repos\Aurora-Samples\src\Aurora.Samples.Parser.Preprocessors\SampleData).

## Run

```powershell
dotnet run --project .\src\Aurora.Samples.Parser.Preprocessors -- batch --input .\src\Aurora.Samples.Parser.Preprocessors\SampleData --output .\artifacts\batch --batch-size 2
dotnet run --project .\src\Aurora.Samples.Parser.Preprocessors -- split-sort --input .\src\Aurora.Samples.Parser.Preprocessors\SampleData --output .\artifacts\split-sort --sort-key bht03
dotnet run --project .\src\Aurora.Samples.Parser.Preprocessors -- split-loop --input .\src\Aurora.Samples.Parser.Preprocessors\SampleData\claims-demo.x12 --output .\artifacts\split-loop --loop 2300 --max-per-file 1
```

## Notes

- The parser here is intentionally lightweight and only targets the included sample-style X12 structure.
- Compliance routing is a sample rule set based on presence of `ST02`, `BHT03`, and at least one `CLM`.
- Loop splitting is intentionally limited to `2300` claim loops for this public sample.
