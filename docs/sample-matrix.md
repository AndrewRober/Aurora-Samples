# Sample Matrix

| Project | Area | Default Behavior | Uses Aurora Release Package |
| --- | --- | --- | --- |
| `Aurora.Samples.Parser.ParseValidate` | Parser | Parses `samples\edi\claim-837p.sample.edi` and prints validation results. | `HIPAAsuite.AuroraParser` |
| `Aurora.Samples.Parser.GenerateAck` | Parser / ACK | Parses, validates, and writes `999` and `TA1` files to the project `output` folder. | `HIPAAsuite.AuroraParser` |
| `Aurora.Samples.Parser.Preprocessors` | Parser / preprocessing | Runs a lightweight local sample workflow. | None |
| `Aurora.Samples.Deidentifier.Basic` | Deidentifier | Applies rules from `samples\config\deidentifier-basic.sample.json`. | `HIPAAsuite.Deidentifier` |
| `Aurora.Samples.Security.PgpEncrypt` | Security / PGP | Generates sample keys, encrypts the sample file, then decrypts it. | `HIPAAsuite.AuroraParser.Security` |
| `Aurora.Samples.Integrations.MailerSftp` | Mailer / SFTP | Creates real Aurora mailer/SFTP objects and prints the plan. Use `LiveMode` to send. | `HIPAAsuite.AuroraModules.Mailer`, `HIPAAsuite.AuroraModules.FTPLibrary` |
| `Aurora.Samples.WinForms.FileNavigatorControl` | WinForms | Opens the real Aurora file navigator demo form. | `HIPAAsuite.AuroraWinFormsControlsLibrary` |
| `Aurora.Samples.WinForms.InformationPanelControl` | WinForms | Opens the real Aurora information panel demo form. | `HIPAAsuite.AuroraWinFormsControlsLibrary` |
