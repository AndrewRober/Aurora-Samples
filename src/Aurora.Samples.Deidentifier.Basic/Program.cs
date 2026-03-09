using AuroraParser;

using HIPAAsuite.AuroraParser.CodeSets;
using HIPAAsuite.Data;
using HIPAAsuite.Deidentifier;
using HIPAAsuite.Deidentifier.Configuration;
using HIPAAsuite.Licensing;

var repoRoot = FindRepoRoot(AppContext.BaseDirectory);
var inputPath = args.Length > 0
    ? ResolvePath(repoRoot, args[0])
    : Path.Combine(repoRoot, "samples", "edi", "claim-837p.sample.edi");
var configPath = args.Length > 1
    ? ResolvePath(repoRoot, args[1])
    : Path.Combine(repoRoot, "samples", "config", "deidentifier-basic.sample.json");
var outputPath = args.Length > 2
    ? ResolvePath(repoRoot, args[2])
    : Path.Combine(repoRoot, "src", "Aurora.Samples.Deidentifier.Basic", "output", "claim-837p.sample.sanitized.edi");

if (!File.Exists(inputPath))
{
    Console.Error.WriteLine($"Input EDI file not found: {inputPath}");
    return 1;
}

if (!File.Exists(configPath))
{
    Console.Error.WriteLine($"Config file not found: {configPath}");
    return 1;
}

InitializeAurora();

var config = DeidentifierConfig.Load(configPath);

using var handler = new CommonEDIHandler();
using var parser = new LazyParserLite(handler);
await parser.ParseAsync(inputPath);

var interchange = handler.Interchanges.FirstOrDefault();
if (interchange is null)
{
    Console.Error.WriteLine("Aurora parsed the file but did not produce an interchange.");
    return 1;
}

var original = interchange.ToString();
var processor = new SegmentDeidentifier(config);
processor.ProcessInterchange(interchange);

var sanitized = interchange.ToString();
Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
await File.WriteAllTextAsync(outputPath, sanitized);

Console.WriteLine("Aurora.Samples.Deidentifier.Basic");
Console.WriteLine($"Input             : {inputPath}");
Console.WriteLine($"Config            : {configPath}");
Console.WriteLine($"Rules             : {config.Rules.Count(rule => rule.Enabled)} enabled");
Console.WriteLine($"Output            : {outputPath}");
Console.WriteLine($"Content changed   : {!string.Equals(original, sanitized, StringComparison.Ordinal)}");

return 0;

static void InitializeAurora()
{
    LicenseManager.Authenticate(Environment.GetEnvironmentVariable("AURORA_LICENSE_TOKEN") ?? "HIPAAsuite@2024!..");
    APFFactory.Initialize(APFFileEnum.Claim_5010x222A1);

    CsvLoader.Instance.StartLoading(new Dictionary<string, CsvLoader.CsvLoadRequest>
    {
        { CsvFileEnum.ICM9_Diags.ToString(), new CsvLoader.CsvLoadRequest(0, hasHeader: false) },
        { CsvFileEnum.ICM9_Procs.ToString(), new CsvLoader.CsvLoadRequest(0, hasHeader: false) },
        { CsvFileEnum.ICD10_Diags.ToString(), new CsvLoader.CsvLoadRequest(0, hasHeader: false) },
        { CsvFileEnum.ICD10_Procs.ToString(), new CsvLoader.CsvLoadRequest(0, hasHeader: false) },
        { CsvFileEnum.States.ToString(), new CsvLoader.CsvLoadRequest(1, hasHeader: false) },
        { CsvFileEnum.ZipCodes.ToString(), new CsvLoader.CsvLoadRequest(2, hasHeader: false) },
        { CsvFileEnum.CountryCodes_ISO_3166_1.ToString(), new CsvLoader.CsvLoadRequest(0, hasHeader: false) },
        { CsvFileEnum.Subdivisions_ISO_3166_2.ToString(), new CsvLoader.CsvLoadRequest(1, hasHeader: false) }
    });
    CsvLoader.Instance.WaitUntilLoadedAsync().GetAwaiter().GetResult();
}

static string ResolvePath(string repoRoot, string path)
    => Path.IsPathRooted(path) ? path : Path.GetFullPath(Path.Combine(repoRoot, path));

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
