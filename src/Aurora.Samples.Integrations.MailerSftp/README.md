# Aurora.Samples.Integrations.MailerSftp

Public-safe transport and notification sample.

## What it shows

- SFTP upload workflow shape
- mail notification workflow shape
- dry-run planning by default so the sample is safe in public environments
- conditional package hooks for `HIPAAsuite.AuroraModules.FTPLibrary` and `HIPAAsuite.AuroraModules.Mailer`

## Run

```powershell
dotnet run --project .\src\Aurora.Samples.Integrations.MailerSftp
dotnet run --project .\src\Aurora.Samples.Integrations.MailerSftp -- .\samples\config\mailer-sftp.sample.json .\samples\edi\claim-837p.sample.edi
```

## Notes

- `LiveMode` is `false` in the sample config by default.
- Use your own private package feed and local credentials before enabling live execution.
