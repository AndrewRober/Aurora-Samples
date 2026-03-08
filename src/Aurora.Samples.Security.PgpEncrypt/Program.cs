using System.Reflection;
using System.Security.Cryptography;
using System.Text;

var repoRoot = FindRepoRoot(AppContext.BaseDirectory);
var inputPath = args.Length > 0 ? ResolvePath(repoRoot, args[0]) : Path.Combine(repoRoot, "samples", "edi", "claim-837p.sample.edi");
var outputPath = args.Length > 1 ? ResolvePath(repoRoot, args[1]) : Path.Combine(repoRoot, "src", "Aurora.Samples.Security.PgpEncrypt", "output", "claim-837p.sample.pgp");
var mode = args.FirstOrDefault(arg => arg.StartsWith("--mode=", StringComparison.OrdinalIgnoreCase))?.Split('=', 2)[1] ?? "demo";

if (!File.Exists(inputPath))
{
    Console.Error.WriteLine($"Input file not found: {inputPath}");
    return 1;
}

Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);

if (string.Equals(mode, "live", StringComparison.OrdinalIgnoreCase))
{
    var assembly = TryLoadAuroraAssembly("HIPAAsuite.AuroraParser.Security");
    if (assembly is null)
    {
        Console.Error.WriteLine("Live mode requires HIPAAsuite.AuroraParser.Security from your private feed or local package source.");
        return 1;
    }

    Console.WriteLine($"Resolved Aurora security assembly: {assembly.GetName().Name}");
    Console.WriteLine("This public sample stops short of invoking live key-store operations without private feed and key material.");
    return 0;
}

var plaintext = await File.ReadAllTextAsync(inputPath);
var payload = Convert.ToBase64String(Encoding.UTF8.GetBytes(plaintext));
await File.WriteAllTextAsync(outputPath, BuildAsciiArmor(payload, inputPath));

var roundTripPath = Path.ChangeExtension(outputPath, ".roundtrip.edi");
var extracted = ExtractAsciiArmor(await File.ReadAllTextAsync(outputPath));
await File.WriteAllTextAsync(roundTripPath, Encoding.UTF8.GetString(Convert.FromBase64String(extracted)));

Console.WriteLine("Aurora.Samples.Security.PgpEncrypt");
Console.WriteLine($"Mode   : {mode}");
Console.WriteLine($"Input  : {inputPath}");
Console.WriteLine($"Output : {outputPath}");
Console.WriteLine($"Verify : {roundTripPath}");
Console.WriteLine("Note   : Demo mode writes an ASCII-armored payload so the sample remains runnable without the commercial security package.");
return 0;

static string BuildAsciiArmor(string base64Payload, string inputPath)
{
    var checksum = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(base64Payload)))[..16];
    return string.Join(Environment.NewLine,
    [
        "-----BEGIN AURORA SAMPLE PGP MESSAGE-----",
        $"Comment: Demo wrapper for {Path.GetFileName(inputPath)}",
        $"Checksum: {checksum}",
        string.Empty,
        base64Payload,
        "-----END AURORA SAMPLE PGP MESSAGE-----"
    ]);
}

static string ExtractAsciiArmor(string armored)
{
    return string.Concat(armored
        .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
        .Where(line => !line.StartsWith("-----", StringComparison.Ordinal) && !line.Contains(':')));
}

static Assembly? TryLoadAuroraAssembly(string assemblyName)
{
    try
    {
        return AppDomain.CurrentDomain.GetAssemblies()
            .FirstOrDefault(assembly => string.Equals(assembly.GetName().Name, assemblyName, StringComparison.OrdinalIgnoreCase))
            ?? Assembly.Load(assemblyName);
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
