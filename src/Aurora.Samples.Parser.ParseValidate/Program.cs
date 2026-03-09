using AuroraParser;

using HIPAAsuite.AuroraParser.CodeSets;
using HIPAAsuite.Data;
using HIPAAsuite.Licensing;

var repoRoot = FindRepoRoot(AppContext.BaseDirectory);
var inputPath = args.Length > 0
    ? ResolvePath(repoRoot, args[0])
    : Path.Combine(repoRoot, "samples", "edi", "claim-837p.sample.edi");

if (!File.Exists(inputPath))
{
    Console.Error.WriteLine($"Input file not found: {inputPath}");
    return 1;
}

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

Console.WriteLine("Aurora.Samples.Parser.ParseValidate");
Console.WriteLine($"Input              : {inputPath}");
Console.WriteLine($"Interchanges       : {handler.Interchanges.Count}");
Console.WriteLine($"Functional groups  : {interchange.FunctionalGroups.Count}");
Console.WriteLine($"Transaction sets   : {interchange.FunctionalGroups.SelectMany(group => group.TransactionSets).Count()}");
Console.WriteLine($"Segments           : {interchange.Segments.Count}");
Console.WriteLine($"Validation issues  : {validator.Errors.Count}");

foreach (var error in validator.Errors.Take(10))
{
    Console.WriteLine($"- {error}");
}

if (validator.Errors.Count > 10)
{
    Console.WriteLine($"... {validator.Errors.Count - 10} more issues omitted.");
}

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
