# Sample Matrix

| Project | Area | Default Mode | Live Aurora Dependency | Description |
| --- | --- | --- | --- |
| `Aurora.Samples.Parser.ParseValidate` | Parser | Demo | Optional `HIPAAsuite.AuroraParser` | Baseline parser sample for loading one inbound EDI file and summarizing validation structure. |
| `Aurora.Samples.Parser.GenerateAck` | Parser / ACK | Demo | Optional `HIPAAsuite.AuroraParser` | Demonstrates the parse/validate-to-ACK workflow and writes sample `999` and `TA1` outputs. |
| `Aurora.Samples.Parser.Preprocessors` | Parser / preprocessing | Local sample implementation | None required | Demonstrates batching, split/sort, and loop-level preprocessing workflows. |
| `Aurora.Samples.Deidentifier.Basic` | Deidentifier | Local sample implementation | None required in current public-safe version | Demonstrates config-driven sanitization of sample EDI content. |
| `Aurora.Samples.Security.PgpEncrypt` | Security / PGP | Demo | Optional `HIPAAsuite.AuroraParser.Security` | Demonstrates a public-safe encryption/decryption workflow with a live Aurora security seam. |
| `Aurora.Samples.Integrations.MailerSftp` | Mailer / SFTP | Dry-run | Optional `HIPAAsuite.AuroraModules.FTPLibrary`, `HIPAAsuite.AuroraModules.Mailer` | Demonstrates transfer plus notification workflow shape without touching real external systems. |
| `Aurora.Samples.WinForms.FileNavigatorControl` | WinForms control | Fallback host UI | Optional `HIPAAsuite.AuroraWinFormsControlsLibrary` | Demonstrates how to host `FileNavigatorTreeView` inside a focused sample form. |
| `Aurora.Samples.WinForms.InformationPanelControl` | WinForms control | Fallback host UI | Optional `HIPAAsuite.AuroraWinFormsControlsLibrary` | Demonstrates how to host `InformationPanel` inside a focused sample form. |

## Interpretation

- `Demo` means the sample executes with public-safe placeholder behavior.
- `Dry-run` means the sample prints the intended workflow without touching external systems.
- `Optional` means the project is already wired so a private Aurora feed can activate the real package path later.
