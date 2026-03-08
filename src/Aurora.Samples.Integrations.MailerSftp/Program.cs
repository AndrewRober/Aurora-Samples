using System.Text.Json;

var repoRoot = FindRepoRoot(AppContext.BaseDirectory);
var configPath = args.Length > 0 ? ResolvePath(repoRoot, args[0]) : Path.Combine(repoRoot, "samples", "config", "mailer-sftp.sample.json");
var inputPath = args.Length > 1 ? ResolvePath(repoRoot, args[1]) : Path.Combine(repoRoot, "samples", "edi", "claim-837p.sample.edi");

if (!File.Exists(inputPath))
{
    Console.Error.WriteLine($"Input file not found: {inputPath}");
    return 1;
}

if (!File.Exists(configPath))
{
    Console.Error.WriteLine($"Config file not found: {configPath}");
    return 1;
}

var config = JsonSerializer.Deserialize<SampleConfig>(await File.ReadAllTextAsync(configPath), new JsonSerializerOptions
{
    PropertyNameCaseInsensitive = true
}) ?? new SampleConfig();

Console.WriteLine("Aurora.Samples.Integrations.MailerSftp");
Console.WriteLine($"Mode      : {(config.LiveMode ? "live" : "dry-run")}");
Console.WriteLine($"Input     : {inputPath}");
Console.WriteLine($"SFTP Host : {config.Sftp.Host}:{config.Sftp.Port} ({config.Sftp.Protocol})");
Console.WriteLine($"Remote    : {config.Sftp.RemotePath}");
Console.WriteLine($"Mail To   : {string.Join(", ", config.Mail.To)}");

if (!config.LiveMode)
{
    Console.WriteLine();
    Console.WriteLine("Dry-run plan:");
    Console.WriteLine($"1. Connect to {config.Sftp.Protocol.ToUpperInvariant()} server as {config.Sftp.Username}.");
    Console.WriteLine($"2. Upload {Path.GetFileName(inputPath)} to {config.Sftp.RemotePath}.");
    Console.WriteLine($"3. Send completion email from {config.Mail.From} to {string.Join(", ", config.Mail.To)}.");
    Console.WriteLine("Note: Keep LiveMode false until private Aurora package feeds and real credentials are configured.");
    return 0;
}

Console.Error.WriteLine("Live mode is intentionally disabled in the public sample until your private Aurora feeds and credentials are configured.");
return 1;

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

internal sealed class SampleConfig
{
    public bool LiveMode { get; init; }
    public SftpConfig Sftp { get; init; } = new();
    public MailConfig Mail { get; init; } = new();
}

internal sealed class SftpConfig
{
    public string Protocol { get; init; } = "sftp";
    public string Host { get; init; } = "sftp.example.com";
    public int Port { get; init; } = 22;
    public string Username { get; init; } = "demo-user";
    public string RemotePath { get; init; } = "/inbound";
}

internal sealed class MailConfig
{
    public string From { get; init; } = "aurora-samples@example.com";
    public string[] To { get; init; } = ["ops@example.com"];
}
