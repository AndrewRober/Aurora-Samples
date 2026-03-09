# Aurora Samples

Simple getting-started demos for the Aurora release packages.

These projects restore Aurora `1.3.8` packages from the sibling repo at `..\HIPAAsuiteAuroraParserRepublishFork\artifacts\nuget` through the local [NuGet.Config](/C:/Users/Administrator/source/repos/Aurora-Samples/NuGet.Config). The samples are intentionally short and direct: no reflection, no private-feed switching, and no source-project fallback.

## What You Need

- This repo at `C:\Users\Administrator\source\repos\Aurora-Samples`
- The release-build repo at `C:\Users\Administrator\source\repos\HIPAAsuiteAuroraParserRepublishFork`
- .NET SDK capable of building `net8.0` and `net8.0-windows`

## Build

```powershell
dotnet build .\Aurora.Samples.slnx
```

## Run

```powershell
dotnet run --project .\src\Aurora.Samples.Parser.ParseValidate
dotnet run --project .\src\Aurora.Samples.Parser.GenerateAck
dotnet run --project .\src\Aurora.Samples.Deidentifier.Basic
dotnet run --project .\src\Aurora.Samples.Security.PgpEncrypt
dotnet run --project .\src\Aurora.Samples.Integrations.MailerSftp
dotnet run --project .\src\Aurora.Samples.Parser.Preprocessors -- batch --input .\src\Aurora.Samples.Parser.Preprocessors\SampleData --output .\artifacts\batch --batch-size 2
```

## Projects

| Project | Focus | Notes |
| --- | --- | --- |
| `Aurora.Samples.Parser.ParseValidate` | Parser | Parses the sample 837P file with Aurora and prints real validation output. |
| `Aurora.Samples.Parser.GenerateAck` | Parser / ACK | Parses, validates, and writes real `999` and `TA1` acknowledgments. |
| `Aurora.Samples.Parser.Preprocessors` | Parser / preprocessing | Small local sample for batching, split/sort, and loop splitting. |
| `Aurora.Samples.Deidentifier.Basic` | Deidentifier | Loads a real deidentifier config and rewrites the sample interchange in place. |
| `Aurora.Samples.Security.PgpEncrypt` | Security | Generates sample OpenPGP keys, encrypts the sample file, then decrypts it back. |
| `Aurora.Samples.Integrations.MailerSftp` | Mailer / SFTP | Creates real Aurora mailer and transport objects; defaults to dry-run. |
| `Aurora.Samples.WinForms.FileNavigatorControl` | WinForms | Minimal host for `FileNavigatorTreeView` and related Aurora controls. |
| `Aurora.Samples.WinForms.InformationPanelControl` | WinForms | Minimal host for `InformationPanel` and related Aurora controls. |

See [docs/sample-matrix.md](/C:/Users/Administrator/source/repos/Aurora-Samples/docs/sample-matrix.md) for the default behavior of each sample.
