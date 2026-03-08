# Aurora.Samples.Deidentifier.Basic

Public-safe console sample for deidentifying a synthetic 837-style EDI payload with JSON-configured replacement rules.

## What it shows

- loading deidentifier settings from `samples/config/deidentifier-basic.sample.json`
- reading a sample EDI claim from `samples/edi/claim-837p.sample.edi`
- applying fixed replacements and deterministic seeded replacements
- writing sanitized output to `src/Aurora.Samples.Deidentifier.Basic/output/`

## Run

```powershell
dotnet run --project src/Aurora.Samples.Deidentifier.Basic
```

Optional arguments:

```powershell
dotnet run --project src/Aurora.Samples.Deidentifier.Basic -- `
  samples/edi/claim-837p.sample.edi `
  samples/config/deidentifier-basic.sample.json `
  src/Aurora.Samples.Deidentifier.Basic/output/custom-output.edi
```

## Aurora package note

This sample is ready for Aurora package integration when the commercial feed and package API contract are available in the build environment.
