using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

var projectDirectory = AppContext.BaseDirectory;
var repoRoot = FindRepoRoot(projectDirectory);

var defaultInputPath = Path.Combine(repoRoot, "samples", "edi", "claim-837p.sample.edi");
var defaultConfigPath = Path.Combine(repoRoot, "samples", "config", "deidentifier-basic.sample.json");
var defaultOutputPath = Path.Combine(repoRoot, "src", "Aurora.Samples.Deidentifier.Basic", "output", "claim-837p.sample.sanitized.edi");

var inputPath = args.Length > 0 ? ResolvePath(repoRoot, args[0]) : defaultInputPath;
var configPath = args.Length > 1 ? ResolvePath(repoRoot, args[1]) : defaultConfigPath;
var outputPath = args.Length > 2 ? ResolvePath(repoRoot, args[2]) : defaultOutputPath;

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

var json = await File.ReadAllTextAsync(configPath);
var options = new JsonSerializerOptions
{
    PropertyNameCaseInsensitive = true,
    ReadCommentHandling = JsonCommentHandling.Skip,
    AllowTrailingCommas = true
};

var config = JsonSerializer.Deserialize<DeidentifierConfig>(json, options)
    ?? throw new InvalidOperationException("Unable to deserialize deidentifier config.");

ValidateConfig(config);

var sourceEdi = await File.ReadAllTextAsync(inputPath);
var (sanitizedEdi, changes) = Deidentify(sourceEdi, config);

Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
await File.WriteAllTextAsync(outputPath, sanitizedEdi);

Console.WriteLine("Aurora.Samples.Deidentifier.Basic");
Console.WriteLine($"Input : {inputPath}");
Console.WriteLine($"Config: {configPath}");
Console.WriteLine($"Output: {outputPath}");
Console.WriteLine($"Changes applied: {changes.Count}");

if (changes.Count == 0)
{
    Console.WriteLine("No matching rules were applied.");
    return 0;
}

Console.WriteLine();
Console.WriteLine("Sample changes:");

foreach (var change in changes.Take(8))
{
    Console.WriteLine(
        $"- {change.SegmentId}[{change.SegmentOccurrence}] element {change.ElementIndex}: " +
        $"'{change.OriginalValue}' -> '{change.SanitizedValue}'");
}

if (changes.Count > 8)
{
    Console.WriteLine($"... {changes.Count - 8} additional changes omitted.");
}

return 0;

static (string SanitizedEdi, List<FieldChange> Changes) Deidentify(string edi, DeidentifierConfig config)
{
    var segments = edi
        .Split(config.SegmentTerminator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .ToList();

    var changes = new List<FieldChange>();
    var segmentCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

    for (var segmentIndex = 0; segmentIndex < segments.Count; segmentIndex++)
    {
        var elements = segments[segmentIndex].Split(config.ElementSeparator);
        if (elements.Length == 0)
        {
            continue;
        }

        var segmentId = elements[0];
        segmentCounts.TryGetValue(segmentId, out var existingCount);
        var occurrence = existingCount + 1;
        segmentCounts[segmentId] = occurrence;

        ApplyFixedRules(elements, segmentId, occurrence, config, changes);
        ApplyDeterministicRules(elements, segmentId, occurrence, config, changes);

        segments[segmentIndex] = string.Join(config.ElementSeparator, elements);
    }

    var sanitizedEdi = string.Join(config.SegmentTerminator, segments) + config.SegmentTerminator;
    return (sanitizedEdi, changes);
}

static void ApplyFixedRules(
    string[] elements,
    string segmentId,
    int occurrence,
    DeidentifierConfig config,
    List<FieldChange> changes)
{
    foreach (var rule in config.FixedReplacements.Where(rule => RuleMatches(elements, segmentId, rule)))
    {
        var elementIndex = rule.ElementIndex;
        var originalValue = elements[elementIndex];
        if (string.IsNullOrWhiteSpace(originalValue))
        {
            continue;
        }

        if (string.Equals(originalValue, rule.Replacement, StringComparison.Ordinal))
        {
            continue;
        }

        elements[elementIndex] = rule.Replacement;
        changes.Add(new FieldChange(segmentId, occurrence, elementIndex, originalValue, rule.Replacement));
    }
}

static void ApplyDeterministicRules(
    string[] elements,
    string segmentId,
    int occurrence,
    DeidentifierConfig config,
    List<FieldChange> changes)
{
    foreach (var rule in config.DeterministicReplacements.Where(rule => RuleMatches(elements, segmentId, rule)))
    {
        var elementIndex = rule.ElementIndex;
        var originalValue = elements[elementIndex];
        if (string.IsNullOrWhiteSpace(originalValue))
        {
            continue;
        }

        var sanitizedValue = CreateDeterministicReplacement(originalValue, config.Seed, rule.Prefix, rule.Length);
        if (string.Equals(originalValue, sanitizedValue, StringComparison.Ordinal))
        {
            continue;
        }

        elements[elementIndex] = sanitizedValue;
        changes.Add(new FieldChange(segmentId, occurrence, elementIndex, originalValue, sanitizedValue));
    }
}

static bool RuleMatches(string[] elements, string segmentId, SegmentRule rule)
{
    if (!string.Equals(elements[0], segmentId, StringComparison.OrdinalIgnoreCase))
    {
        return false;
    }

    if (!string.Equals(rule.SegmentId, segmentId, StringComparison.OrdinalIgnoreCase))
    {
        return false;
    }

    if (rule.ElementIndex <= 0 || rule.ElementIndex >= elements.Length)
    {
        return false;
    }

    if (rule.QualifierElementIndex is null || string.IsNullOrWhiteSpace(rule.QualifierValue))
    {
        return true;
    }

    var qualifierIndex = rule.QualifierElementIndex.Value;
    if (qualifierIndex <= 0 || qualifierIndex >= elements.Length)
    {
        return false;
    }

    return string.Equals(elements[qualifierIndex], rule.QualifierValue, StringComparison.OrdinalIgnoreCase);
}

static string CreateDeterministicReplacement(string originalValue, string seed, string prefix, int length)
{
    using var sha256 = SHA256.Create();
    var hash = sha256.ComputeHash(Encoding.UTF8.GetBytes($"{seed}|{originalValue}"));
    const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    var builder = new StringBuilder(prefix);
    for (var index = 0; builder.Length < length; index++)
    {
        builder.Append(alphabet[hash[index % hash.Length] % alphabet.Length]);
    }

    return builder.ToString(0, length);
}

static void ValidateConfig(DeidentifierConfig config)
{
    if (string.IsNullOrWhiteSpace(config.Seed))
    {
        throw new InvalidOperationException("The config must provide a non-empty seed.");
    }

    if (config.ElementSeparator == '\0')
    {
        throw new InvalidOperationException("The config must provide an element separator.");
    }

    if (config.SegmentTerminator == '\0')
    {
        throw new InvalidOperationException("The config must provide a segment terminator.");
    }
}

static string ResolvePath(string repoRoot, string path)
{
    return Path.IsPathRooted(path) ? path : Path.GetFullPath(Path.Combine(repoRoot, path));
}

static string FindRepoRoot(string startingDirectory)
{
    var directory = new DirectoryInfo(startingDirectory);
    while (directory is not null)
    {
        if (directory.GetDirectories("docs").Any(candidate => candidate.Name.Equals("docs", StringComparison.OrdinalIgnoreCase)))
        {
            return directory.FullName;
        }

        directory = directory.Parent;
    }

    throw new DirectoryNotFoundException("Unable to locate the repository root from the current project.");
}

internal sealed class DeidentifierConfig
{
    public char SegmentTerminator { get; init; } = '~';
    public char ElementSeparator { get; init; } = '*';
    public string Seed { get; init; } = string.Empty;
    public List<FixedReplacementRule> FixedReplacements { get; init; } = [];
    public List<DeterministicReplacementRule> DeterministicReplacements { get; init; } = [];
}

internal abstract class SegmentRule
{
    public string SegmentId { get; init; } = string.Empty;
    public int ElementIndex { get; init; }
    public int? QualifierElementIndex { get; init; }
    public string? QualifierValue { get; init; }
}

internal sealed class FixedReplacementRule : SegmentRule
{
    public string Replacement { get; init; } = string.Empty;
}

internal sealed class DeterministicReplacementRule : SegmentRule
{
    public string Prefix { get; init; } = "X";
    public int Length { get; init; } = 10;
}

internal sealed record FieldChange(
    string SegmentId,
    int SegmentOccurrence,
    int ElementIndex,
    string OriginalValue,
    string SanitizedValue);
