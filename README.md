# Aurora Samples

Public-facing sample solution for teams integrating HIPAAsuite Aurora libraries into parser, compliance, transport, security, and WinForms workflows.

Official website: https://www.hipaasuite.com/

## Branding

The repo is prepared for the Aurora logo at:

- `docs/assets/aurora-logo.png`

Once the logo file is added at that path, this README can render it directly and reuse it across docs and release assets without changing the repo structure.

## Overview

This repository is intentionally consumer-oriented. It shows how Aurora packages fit into real application workflows while keeping the public samples repo separate from the commercial source tree.

## Sample Catalog

| Project | Focus | Description |
| --- | --- | --- |
| [`Aurora.Samples.Parser.ParseValidate`](./src/Aurora.Samples.Parser.ParseValidate) | Parser | Baseline parse-and-validate sample for one inbound EDI file. |
| [`Aurora.Samples.Parser.GenerateAck`](./src/Aurora.Samples.Parser.GenerateAck) | Parser / ACK | Parse/validate-to-ACK workflow that demonstrates `999` and `TA1` output shape. |
| [`Aurora.Samples.Parser.Preprocessors`](./src/Aurora.Samples.Parser.Preprocessors) | Parser / preprocessing | Batching, split/sort, and loop-level preprocessing workflows. |
| [`Aurora.Samples.Deidentifier.Basic`](./src/Aurora.Samples.Deidentifier.Basic) | Deidentifier | Config-driven sample for sanitizing EDI content. |
| [`Aurora.Samples.Security.PgpEncrypt`](./src/Aurora.Samples.Security.PgpEncrypt) | Security | Public-safe PGP-style encryption/decryption workflow with a live Aurora seam. |
| [`Aurora.Samples.Integrations.MailerSftp`](./src/Aurora.Samples.Integrations.MailerSftp) | Mailer / SFTP | Dry-run integration sample for transfer plus notification workflows. |
| [`Aurora.Samples.WinForms.FileNavigatorControl`](./src/Aurora.Samples.WinForms.FileNavigatorControl) | WinForms | Hosting sample for `FileNavigatorTreeView`. |
| [`Aurora.Samples.WinForms.InformationPanelControl`](./src/Aurora.Samples.WinForms.InformationPanelControl) | WinForms | Hosting sample for `InformationPanel`. |

## Public Repo Boundaries

- `HIPAAsuite.AuroraObjectsTransformers` and `HIPAAsuite.AuroraParser.API` are intentionally excluded.
- The solution is designed to build without access to private Aurora feeds.
- Where Aurora packages are not available publicly, samples use public-safe demo or dry-run behavior and expose the integration seam for live environments.
- Production package usage should point back to https://www.hipaasuite.com/ for product and licensing context.

## Execution Modes

- `Demo`: the sample runs with safe placeholder behavior so the repo stays executable without commercial package access.
- `Dry-run`: the sample prints the intended workflow without touching external systems.
- `Live seam`: the project is already shaped so your private Aurora feed can activate the real package path later.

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

## Project Links

- Sample coverage and mode summary: [docs/sample-matrix.md](./docs/sample-matrix.md)
- Branding asset slot: [docs/assets](./docs/assets)
- Official site: https://www.hipaasuite.com/
