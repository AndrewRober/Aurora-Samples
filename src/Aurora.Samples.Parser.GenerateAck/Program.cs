using System.Reflection;
using System.Text;

var repoRoot = FindRepoRoot(AppContext.BaseDirectory);
var inputPath = args.Length > 0 ? ResolvePath(repoRoot, args[0]) : Path.Combine(repoRoot, "samples", "edi", "claim-837p.sample.edi");
var outputDir = args.Length > 1 ? ResolvePath(repoRoot, args[1]) : Path.Combine(repoRoot, "src", "Aurora.Samples.Parser.GenerateAck", "output");
var mode = args.FirstOrDefault(arg => arg.StartsWith("--mode=", StringComparison.OrdinalIgnoreCase))?.Split('=', 2)[1] ?? "demo";

if (!File.Exists(inputPath))
{
    Console.Error.WriteLine($"Input file not found: {inputPath}");
    return 1;
}

Directory.CreateDirectory(outputDir);
var inputText = await File.ReadAllTextAsync(inputPath);

if (string.Equals(mode, "live", StringComparison.OrdinalIgnoreCase))
{
    var assembly = TryLoadAuroraAssembly();
    if (assembly is null)
    {
        Console.Error.WriteLine("Live mode requires HIPAAsuite.AuroraParser from your private feed or local package source.");
        return 1;
    }

    var typeNames = assembly.GetTypes()
        .Where(type => type.FullName is not null && (type.FullName.Contains("Ack999Generator", StringComparison.OrdinalIgnoreCase) || type.FullName.Contains("TA1Generator", StringComparison.OrdinalIgnoreCase)))
        .Select(type => type.FullName!)
        .OrderBy(name => name)
        .ToArray();

    Console.WriteLine("Aurora.Samples.Parser.GenerateAck");
    Console.WriteLine("Live mode resolved Aurora assembly and discovered ACK-related public types:");
    foreach (var typeName in typeNames)
    {
        Console.WriteLine($"- {typeName}");
    }

    Console.WriteLine("This public sample leaves final generator invocation to your environment-specific parser/bootstrap setup.");
    return 0;
}

var controlNumber = ExtractValue(inputText, "ISA", 13) ?? DateTime.UtcNow.ToString("HHmmss");
var ack999Path = Path.Combine(outputDir, $"{Path.GetFileNameWithoutExtension(inputPath)}.999");
var ta1Path = Path.Combine(outputDir, $"{Path.GetFileNameWithoutExtension(inputPath)}.ta1");

await File.WriteAllTextAsync(ack999Path, BuildDemo999(controlNumber));
await File.WriteAllTextAsync(ta1Path, BuildDemoTa1(controlNumber));

Console.WriteLine("Aurora.Samples.Parser.GenerateAck");
Console.WriteLine($"Mode   : {mode}");
Console.WriteLine($"Input  : {inputPath}");
Console.WriteLine($"999    : {ack999Path}");
Console.WriteLine($"TA1    : {ta1Path}");
Console.WriteLine("Note   : Demo mode writes sample acknowledgment payloads so the workflow stays runnable without private Aurora packages.");
return 0;

static string BuildDemo999(string controlNumber)
{
    var timestamp = DateTime.UtcNow;
    return string.Join('~',
    [
        $"ISA*00*          *00*          *ZZ*AURORASAMPLE   *ZZ*TRADINGPARTNER *{timestamp:yyMMdd}*{timestamp:HHmm}*^*00501*{controlNumber.PadLeft(9, '0')}*0*T*:",
        $"GS*FA*AURORA*PARTNER*{timestamp:yyyyMMdd}*{timestamp:HHmm}*1*X*005010X231A1",
        "ST*999*0001*005010X231A1",
        "AK1*HC*1",
        "AK9*A*1*1*1",
        "SE*5*0001",
        "GE*1*1",
        $"IEA*1*{controlNumber.PadLeft(9, '0')}",
        string.Empty
    ]);
}

static string BuildDemoTa1(string controlNumber)
{
    var timestamp = DateTime.UtcNow;
    return $"TA1*{controlNumber.PadLeft(9, '0')}*{timestamp:yyMMdd}*{timestamp:HHmm}*A*000~";
}

static string? ExtractValue(string edi, string segmentId, int elementIndex)
{
    var segment = edi.Split('~', StringSplitOptions.RemoveEmptyEntries)
        .FirstOrDefault(line => line.StartsWith(segmentId + "*", StringComparison.OrdinalIgnoreCase));
    if (segment is null)
    {
        return null;
    }

    var parts = segment.Split('*');
    return parts.Length > elementIndex ? parts[elementIndex] : null;
}

static Assembly? TryLoadAuroraAssembly()
{
    try
    {
        return AppDomain.CurrentDomain.GetAssemblies()
            .FirstOrDefault(assembly => string.Equals(assembly.GetName().Name, "HIPAAsuite.AuroraParser", StringComparison.OrdinalIgnoreCase))
            ?? Assembly.Load("HIPAAsuite.AuroraParser");
    }
    catch
    {
        return null;
    }
}

static string ResolvePath(string repoRoot, string path) =>
    Path.IsPathRooted(path) ? path : Path.GetFullPath(Path.Combine(repoRoot, path));

static string FindRepoRoot(string startingDirectory)
{
    var directory = new DirectoryInfo(startingDirectory);
    while (directory is not null)
    {
        if (directory.GetDirectories("docs").Any())
        {
            return directory.FullName;
        }

        directory = directory.Parent;
    }

    throw new DirectoryNotFoundException("Unable to locate repository root.");
}
