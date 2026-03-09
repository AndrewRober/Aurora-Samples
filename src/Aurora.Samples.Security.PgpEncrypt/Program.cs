using HIPAAsuite.AuroraParser.Security;
using HIPAAsuite.Licensing;

var repoRoot = FindRepoRoot(AppContext.BaseDirectory);
var inputPath = args.Length > 0
    ? ResolvePath(repoRoot, args[0])
    : Path.Combine(repoRoot, "samples", "edi", "claim-837p.sample.edi");
var outputDir = args.Length > 1
    ? ResolvePath(repoRoot, args[1])
    : Path.Combine(repoRoot, "src", "Aurora.Samples.Security.PgpEncrypt", "output");

if (!File.Exists(inputPath))
{
    Console.Error.WriteLine($"Input file not found: {inputPath}");
    return 1;
}

Directory.CreateDirectory(outputDir);
LicenseManager.Authenticate(Environment.GetEnvironmentVariable("AURORA_LICENSE_TOKEN") ?? "HIPAAsuite@2024!..");

const string partnerUserId = "Aurora Sample Partner <partner@example.com>";
const string passphrase = "aurora-demo-passphrase";

var (publicKeyArmored, privateKeyArmored) = PgpKeyGenerator.GenerateRsaKeyPair(partnerUserId, passphrase);

var keyStore = new PgpKeyStore();
keyStore.AddPublicKeyRingFromString(publicKeyArmored);
keyStore.AddSecretKeyRingFromString(privateKeyArmored);

var crypto = new PgpCryptoService(
    keyStore,
    new PgpEncryptionSettings(partnerUserId, passphrase));

var encryptedPath = Path.Combine(outputDir, $"{Path.GetFileNameWithoutExtension(inputPath)}.pgp");
var roundTripPath = Path.Combine(outputDir, $"{Path.GetFileNameWithoutExtension(inputPath)}.roundtrip.edi");
var publicKeyPath = Path.Combine(outputDir, "sample-public.asc");
var privateKeyPath = Path.Combine(outputDir, "sample-private.asc");

await File.WriteAllTextAsync(publicKeyPath, publicKeyArmored);
await File.WriteAllTextAsync(privateKeyPath, privateKeyArmored);

crypto.EncryptFile(inputPath, encryptedPath, partnerUserId);
crypto.DecryptFile(encryptedPath, roundTripPath);

Console.WriteLine("Aurora.Samples.Security.PgpEncrypt");
Console.WriteLine($"Input       : {inputPath}");
Console.WriteLine($"Encrypted   : {encryptedPath}");
Console.WriteLine($"Round-trip  : {roundTripPath}");
Console.WriteLine($"Public key  : {publicKeyPath}");
Console.WriteLine($"Private key : {privateKeyPath}");

return 0;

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
