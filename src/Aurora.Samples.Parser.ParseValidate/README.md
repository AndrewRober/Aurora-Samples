# Aurora.Samples.Parser.ParseValidate

Public-safe parser entry sample.

## What it shows

- the baseline Aurora consumer workflow
- parse-and-validate structure for one inbound EDI file
- demo mode that stays runnable without a private Aurora feed
- live integration seam for `HIPAAsuite.AuroraParser` when `AuroraPackageVersion` is supplied

## Run

```powershell
dotnet run --project .\src\Aurora.Samples.Parser.ParseValidate
dotnet run --project .\src\Aurora.Samples.Parser.ParseValidate -- --mode=live
```

## Notes

- `demo` mode summarizes interchange, group, transaction, and segment counts from the sample file.
- `live` mode expects a private Aurora package source and environment-specific licensing/bootstrap configuration.
