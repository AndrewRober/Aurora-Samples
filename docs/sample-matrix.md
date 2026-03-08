# Sample Matrix

| Project | Area | Default Mode | Live Aurora Dependency |
| --- | --- | --- | --- |
| `Aurora.Samples.Parser.ParseValidate` | Parser | Demo | Optional `HIPAAsuite.AuroraParser` |
| `Aurora.Samples.Parser.GenerateAck` | Parser / ACK | Demo | Optional `HIPAAsuite.AuroraParser` |
| `Aurora.Samples.Parser.Preprocessors` | Parser / preprocessing | Local sample implementation | None required |
| `Aurora.Samples.Deidentifier.Basic` | Deidentifier | Local sample implementation | None required in current public-safe version |
| `Aurora.Samples.Security.PgpEncrypt` | Security / PGP | Demo | Optional `HIPAAsuite.AuroraParser.Security` |
| `Aurora.Samples.Integrations.MailerSftp` | Mailer / SFTP | Dry-run | Optional `HIPAAsuite.AuroraModules.FTPLibrary`, `HIPAAsuite.AuroraModules.Mailer` |
| `Aurora.Samples.WinForms.FileNavigatorControl` | WinForms control | Fallback host UI | Optional `HIPAAsuite.AuroraWinFormsControlsLibrary` |
| `Aurora.Samples.WinForms.InformationPanelControl` | WinForms control | Fallback host UI | Optional `HIPAAsuite.AuroraWinFormsControlsLibrary` |

## Interpretation

- `Demo` means the sample executes with public-safe placeholder behavior.
- `Dry-run` means the sample prints the intended workflow without touching external systems.
- `Optional` means the project is already wired so a private Aurora feed can activate the real package path later.
