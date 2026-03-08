# Aurora Samples

Public-facing sample solution for Aurora library consumers.

Official website: https://www.hipaasuite.com/

## Branding

The repo is prepared for the Aurora logo at:

- `docs/assets/aurora-logo.png`

Once the provided logo image is added at that path, it can be rendered at the top of this README and reused across docs/screenshots without changing the repo structure.

## Overview

This repository shows how to integrate Aurora packages into real consumer applications while keeping the public samples repo separate from the commercial source tree.

## Included projects

- `Aurora.Samples.Parser.ParseValidate`
- `Aurora.Samples.Parser.GenerateAck`
- `Aurora.Samples.Parser.Preprocessors`
- `Aurora.Samples.Deidentifier.Basic`
- `Aurora.Samples.Security.PgpEncrypt`
- `Aurora.Samples.Integrations.MailerSftp`
- `Aurora.Samples.WinForms.FileNavigatorControl`
- `Aurora.Samples.WinForms.InformationPanelControl`

## Notes

- `HIPAAsuite.AuroraObjectsTransformers` and `HIPAAsuite.AuroraParser.API` are intentionally excluded.
- The solution is designed to build without access to private Aurora feeds.
- Where Aurora packages are not available publicly, samples use a public-safe demo or dry-run mode and expose the integration seam for live environments.
- Production package usage should point back to https://www.hipaasuite.com/ for product and licensing context.

## Sample Matrix

See [sample-matrix.md](C:\Users\Administrator\source\repos\Aurora-Samples\docs\sample-matrix.md) for the mode and dependency status of each sample.

## Build

```powershell
dotnet build .\Aurora.Samples.slnx
```

## Run examples

```powershell
dotnet run --project .\src\Aurora.Samples.Parser.ParseValidate
dotnet run --project .\src\Aurora.Samples.Parser.GenerateAck
dotnet run --project .\src\Aurora.Samples.Parser.Preprocessors -- batch --input .\src\Aurora.Samples.Parser.Preprocessors\SampleData --output .\artifacts\batch --batch-size 2
dotnet run --project .\src\Aurora.Samples.Deidentifier.Basic
dotnet run --project .\src\Aurora.Samples.Security.PgpEncrypt
dotnet run --project .\src\Aurora.Samples.Integrations.MailerSftp
```

See [sample-matrix.md](C:\Users\Administrator\source\repos\Aurora-Samples\docs\sample-matrix.md) for the current sample coverage and mode/dependency summary.
