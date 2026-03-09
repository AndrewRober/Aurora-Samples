using AuroraParser;

using HIPAAsuite.AuroraParser.CodeSets;
using HIPAAsuite.Data;
using HIPAAsuite.Licensing;

var repoRoot = FindRepoRoot(AppContext.BaseDirectory);
var inputPath = args.Length > 0
    ? ResolvePath(repoRoot, args[0])
    : Path.Combine(repoRoot, "samples", "edi", "claim-837p.sample.edi");
var outputDir = args.Length > 1
    ? ResolvePath(repoRoot, args[1])
    : Path.Combine(repoRoot, "src", "Aurora.Samples.Parser.GenerateAck", "output");

if (!File.Exists(inputPath))
{
    Console.Error.WriteLine($"Input file not found: {inputPath}");
    return 1;
}

Directory.CreateDirectory(outputDir);
InitializeAurora();

using var handler = new CommonEDIHandler();
using var parser = new LazyParserLite(handler);
await parser.ParseAsync(inputPath);

var interchange = handler.Interchanges.FirstOrDefault();
if (interchange is null)
{
    Console.Error.WriteLine("Aurora parsed the file but did not produce an interchange.");
    return 1;
}

var validator = Validator.GetValidator(interchange);
validator.ValidateInterchange();

var functionalGroup = interchange.FunctionalGroups.First();
var positionalErrors = validator.Errors.OfType<IPositionalEDIError>().ToList();
var stCounter = 1;

var ack999 = new EDIGenerator.Ack999Line.Assembly.Ack999Generator(
    functionalGroup,
    positionalErrors,
    true,
    ref stCounter,
    out _).ToString();

var ta1 = new EDIGenerator.TA1Line.Assembly.TA1Generator(
    interchange,
    positionalErrors,
    true,
    out _).ToString();

var baseName = Path.GetFileNameWithoutExtension(inputPath);
var ack999Path = Path.Combine(outputDir, $"{baseName}.999");
var ta1Path = Path.Combine(outputDir, $"{baseName}.ta1");

await File.WriteAllTextAsync(ack999Path, ack999);
await File.WriteAllTextAsync(ta1Path, ta1);

Console.WriteLine("Aurora.Samples.Parser.GenerateAck");
Console.WriteLine($"Input             : {inputPath}");
Console.WriteLine($"Validation issues : {validator.Errors.Count}");
Console.WriteLine($"999 output        : {ack999Path}");
Console.WriteLine($"TA1 output        : {ta1Path}");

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
