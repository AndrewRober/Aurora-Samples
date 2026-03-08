# Aurora.Samples.WinForms.FileNavigatorControl

Public-safe `net8.0-windows` WinForms sample that demonstrates how to host `FileNavigatorTreeView` against parsed and validated EDI content without cloning the internal product shell.

## What it shows

- a single focused form with `Open File`, `Load Sample`, and flat or hierarchical navigation modes
- parsed synthetic X12 content and lightweight sample validation feedback
- line-sync behavior between navigator selection and a text viewer
- optional live activation of `HIPAAsuite.AuroraWinFormsControlsLibrary` and `HIPAAsuite.AuroraParser` when `AuroraPackageVersion` is restored from a private feed

## Run

```powershell
dotnet run --project .\src\Aurora.Samples.WinForms.FileNavigatorControl
```

## Live Aurora package mode

When a private Aurora feed is configured, restore with:

```powershell
dotnet build .\src\Aurora.Samples.WinForms.FileNavigatorControl\Aurora.Samples.WinForms.FileNavigatorControl.csproj /p:AuroraPackageVersion=<version>
```

The sample will attempt to:

- load `FileNavigatorTreeView`
- discover a writable `Validator` property
- parse the selected file through public Aurora entry points by reflection
- assign the resulting validator when the environment exposes a compatible public contract

If that handoff is not available, the form falls back to the built-in sample tree so the UI remains runnable.
