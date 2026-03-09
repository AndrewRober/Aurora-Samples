using System.Security.Authentication;
using System.Text.Json;

using HIPAAsuite.AuroraModules.FTPLibrary;
using HIPAAsuite.AuroraModules.Mailer.Abstractions;
using HIPAAsuite.AuroraModules.Mailer.Models;
using HIPAAsuite.AuroraModules.Mailer.Services;
using HIPAAsuite.Licensing;

using MailKit.Security;

var repoRoot = FindRepoRoot(AppContext.BaseDirectory);
var configPath = args.Length > 0
    ? ResolvePath(repoRoot, args[0])
    : Path.Combine(repoRoot, "samples", "config", "mailer-sftp.sample.json");
var inputPath = args.Length > 1
    ? ResolvePath(repoRoot, args[1])
    : Path.Combine(repoRoot, "samples", "edi", "claim-837p.sample.edi");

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

var config = JsonSerializer.Deserialize<SampleConfig>(
    await File.ReadAllTextAsync(configPath),
    new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new SampleConfig();

var server = BuildServerInformation(config.Sftp);
var remoteFile = $"{config.Sftp.RemotePath.TrimEnd('/')}/{Path.GetFileName(inputPath)}";
var message = BuildEmailMessage(config, inputPath, remoteFile);

Console.WriteLine("Aurora.Samples.Integrations.MailerSftp");
Console.WriteLine($"Mode          : {(config.LiveMode ? "live" : "dry-run")}");
Console.WriteLine($"Input         : {inputPath}");
Console.WriteLine($"Remote upload : {remoteFile}");
Console.WriteLine($"SMTP host     : {config.Mail.Host}:{config.Mail.Port}");
Console.WriteLine($"Mail to       : {string.Join(", ", message.To)}");

if (!config.LiveMode)
{
    Console.WriteLine();
    Console.WriteLine("Dry-run objects were created with the real Aurora package types:");
    Console.WriteLine($"- {server.Protocol} via {nameof(RemoteClientFactory)}");
    Console.WriteLine($"- {nameof(EmailMessage)} and {nameof(MailKitMailer)}");
    return 0;
}

LicenseManager.Authenticate(Environment.GetEnvironmentVariable("AURORA_LICENSE_TOKEN") ?? "HIPAAsuite@2024!..");

IRemoteClient? client = null;
try
{
    client = RemoteClientFactory.CreateClient(server);
    client.Connect();

    if (!client.DirectoryExists(config.Sftp.RemotePath))
    {
        client.CreateDirectory(config.Sftp.RemotePath);
    }

    client.UploadFile(inputPath, remoteFile);
    client.Disconnect();

    using var attachmentStream = File.OpenRead(inputPath);
    message.Attachments.Add(Path.GetFileName(inputPath), attachmentStream);

    var mailer = new MailKitMailer(new SampleMailConfiguration(config.Mail));
    await mailer.SendAsync(message);
}
finally
{
    try
    {
        client?.Disconnect();
    }
    catch
    {
    }

    (client as IDisposable)?.Dispose();
}

Console.WriteLine("Upload and notification completed.");
return 0;

static ServerInformation BuildServerInformation(SftpConfig config)
{
    var protocol = config.Protocol.Equals("ftp", StringComparison.OrdinalIgnoreCase)
        ? ProtocolTypeEnum.FTP
        : config.Protocol.Equals("ftps", StringComparison.OrdinalIgnoreCase)
            ? ProtocolTypeEnum.FTPS
            : ProtocolTypeEnum.SFTP;

    return new ServerInformation
    {
        Protocol = protocol,
        Host = config.Host,
        Port = config.Port,
        Credentials = new UserPassCredentials
        {
            Username = config.Username,
            Password = config.Password
        }
    };
}

static EmailMessage BuildEmailMessage(SampleConfig config, string inputPath, string remoteFile)
{
    return new EmailMessage
    {
        From = config.Mail.From,
        To = config.Mail.To.ToList(),
        Subject = $"Aurora sample delivery: {Path.GetFileName(inputPath)}",
        Body = $"Uploaded {Path.GetFileName(inputPath)} to {remoteFile}.",
        IsHtml = false
    };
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
    public string Password { get; init; } = "demo-password";
    public string RemotePath { get; init; } = "/inbound";
}

internal sealed class MailConfig
{
    public string Host { get; init; } = "localhost";
    public int Port { get; init; } = 1025;
    public string Username { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
    public string From { get; init; } = "aurora-samples@example.com";
    public string[] To { get; init; } = ["ops@example.com"];
}

internal sealed class SampleMailConfiguration(MailConfig config) : IMailConfiguration
{
    public string Host => config.Host;
    public int Port => config.Port;
    public string Username => config.Username;
    public string Password => config.Password;
    public SecureSocketOptions SecureSocketOptions => SecureSocketOptions.None;
    public SslProtocols SslProtocols => SslProtocols.None;
}
