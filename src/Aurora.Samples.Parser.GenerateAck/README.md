# Aurora.Samples.Parser.GenerateAck

Public-safe acknowledgment workflow sample.

## What it shows

- parse/validate-to-ACK workflow shape
- generation targets for `999` and `TA1`
- demo output files that keep the sample runnable without private Aurora packages
- live discovery of ACK-related Aurora types when `HIPAAsuite.AuroraParser` is available

## Run

```powershell
dotnet run --project .\src\Aurora.Samples.Parser.GenerateAck
dotnet run --project .\src\Aurora.Samples.Parser.GenerateAck -- --mode=live
```

## Output

Demo mode writes:

- `output/*.999`
- `output/*.ta1`

These are intentionally sample acknowledgments, not a substitute for full Aurora generator invocation in a licensed environment.
