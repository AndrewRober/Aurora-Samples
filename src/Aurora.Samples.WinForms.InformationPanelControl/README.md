# Aurora.Samples.WinForms.InformationPanelControl

Public-safe WinForms sample for embedding `InformationPanel` behavior against parsed and validated EDI content without copying the internal product shell.

## What it shows

- loading a bundled synthetic 837-style EDI sample or opening another local EDI file
- parsing the file into simple loop and segment selections suitable for a focused sample UI
- surfacing a small validation summary alongside the selected node list
- hosting a public-safe information panel that mirrors the loop/segment refresh workflow
- leaving a live Aurora integration path in place for environments that restore `HIPAAsuite.AuroraParser` and `HIPAAsuite.AuroraWinFormsControlsLibrary`

## Run

```powershell
dotnet run --project src/Aurora.Samples.WinForms.InformationPanelControl
```

## Aurora package note

The sample is runnable without private feeds. If `AuroraPackageVersion` is supplied during restore/build, the project also restores the Aurora WinForms and parser packages so the project can be extended to hand real `LoopStandard` and `SegmentStandard` instances to `InformationPanel.RefreshDisplay(...)`.
