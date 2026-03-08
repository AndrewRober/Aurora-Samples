using System.Reflection;
using System.Text.Json;

namespace Aurora.Samples.Parser.ParseValidate;

internal static class Program
{
    private const string ExampleConfigFileName = "appsettings.example.json";
    private const string DefaultSampleRelativePath = "Samples/sample-837.synthetic.edi";

    public static async Task<int> Main(string[] args)
    {
        var settings = await SampleSettings.LoadAsync(args).ConfigureAwait(false);

        if (settings.WriteExampleConfig)
        {
            await ExampleConfigWriter.WriteAsync(settings.WorkingDirectory).ConfigureAwait(false);
            Console.WriteLine($"Wrote {ExampleConfigFileName} to {settings.WorkingDirectory}");
            return 0;
        }

        IParseValidateRunner runner = settings.Mode.Equals("live", StringComparison.OrdinalIgnoreCase)
            ? new AuroraReflectionRunner()
            : new DemoParseValidateRunner();

        var result = await runner.RunAsync(settings).ConfigureAwait(false);
        result.WriteToConsole();
        return result.ExitCode;
    }

    private sealed record SampleSettings(
        string Mode,
        string InputPath,
        string WorkingDirectory,
        string? LicenseValue,
        string? LicenseValueSecondary,
        string[] ApfInitializeArguments,
        bool WriteExampleConfig)
    {
        public static async Task<SampleSettings> LoadAsync(string[] args)
        {
            var workingDirectory = AppContext.BaseDirectory;
            var configPath = Path.Combine(workingDirectory, ExampleConfigFileName);
            var jsonSettings = File.Exists(configPath)
                ? await JsonSerializer.DeserializeAsync<ConfigFile>(
                    File.OpenRead(configPath),
                    JsonOptions.Default).ConfigureAwait(false)
                : null;

            var parsedArgs = ArgumentParser.Parse(args);
            var mode = parsedArgs.TryGetValue("mode", out var argMode)
                ? argMode
                : jsonSettings?.Aurora?.Mode ?? "demo";
            var inputPath = parsedArgs.TryGetValue("input", out var argInput)
                ? argInput
                : jsonSettings?.Aurora?.InputPath ?? DefaultSampleRelativePath;
            var fullInputPath = Path.GetFullPath(Path.Combine(workingDirectory, inputPath));

            return new SampleSettings(
                Mode: mode,
                InputPath: fullInputPath,
                WorkingDirectory: workingDirectory,
                LicenseValue: Environment.GetEnvironmentVariable(jsonSettings?.Aurora?.LicenseValueEnvVar ?? "AURORA_LICENSE_KEY"),
                LicenseValueSecondary: Environment.GetEnvironmentVariable(jsonSettings?.Aurora?.LicenseValueSecondaryEnvVar ?? "AURORA_LICENSE_NAME"),
                ApfInitializeArguments: jsonSettings?.Aurora?.ApfInitializeArguments ?? Array.Empty<string>(),
                WriteExampleConfig: parsedArgs.ContainsKey("write-example-config"));
        }
    }

    private interface IParseValidateRunner
    {
        Task<RunResult> RunAsync(SampleSettings settings);
    }

    private sealed class DemoParseValidateRunner : IParseValidateRunner
    {
        public Task<RunResult> RunAsync(SampleSettings settings)
        {
            if (!File.Exists(settings.InputPath))
            {
                return Task.FromResult(RunResult.Error($"Input file not found: {settings.InputPath}"));
            }

            var contents = File.ReadAllText(settings.InputPath);
            var summary = EdiInspector.Inspect(contents);
            var issues = DemoValidator.Validate(summary);

            return Task.FromResult(RunResult.Success(
                mode: "demo",
                inputPath: settings.InputPath,
                summary: summary,
                issues: issues,
                notes:
                [
                    "Demo mode keeps the sample runnable without access to Aurora packages or license secrets.",
                    "Switch to --mode live after configuring a private feed, AuroraPackageVersion, and license environment variables."
                ]));
        }
    }

    private sealed class AuroraReflectionRunner : IParseValidateRunner
    {
        public Task<RunResult> RunAsync(SampleSettings settings)
        {
            if (!File.Exists(settings.InputPath))
            {
                return Task.FromResult(RunResult.Error($"Input file not found: {settings.InputPath}"));
            }

            var assembly = TryLoadAuroraAssembly();
            if (assembly is null)
            {
                return Task.FromResult(RunResult.Error(
                    "Live mode could not load HIPAAsuite.AuroraParser. Restore with /p:AuroraPackageVersion=<version> against your Aurora feed, or run in demo mode."));
            }

            var licenseManager = TypeLocator.FindBySimpleName(assembly, "LicenseManager");
            var apfFactory = TypeLocator.FindBySimpleName(assembly, "APFFactory");
            var commonHandler = TypeLocator.FindBySimpleName(assembly, "CommonEDIHandler");
            var lazyParserLite = TypeLocator.FindBySimpleName(assembly, "LazyParserLite");

            if (licenseManager is null || apfFactory is null || commonHandler is null || lazyParserLite is null)
            {
                return Task.FromResult(RunResult.Error(
                    "Live mode found the Aurora assembly but could not resolve one or more expected public entry points: LicenseManager, APFFactory, CommonEDIHandler, LazyParserLite."));
            }

            var actions = new List<string>();

            try
            {
                if (!string.IsNullOrWhiteSpace(settings.LicenseValue))
                {
                    ReflectionInvoker.TryInvokeBestMatch(
                        licenseManager,
                        instance: null,
                        "Authenticate",
                        actions,
                        settings.LicenseValue,
                        settings.LicenseValueSecondary);
                }

                if (settings.ApfInitializeArguments.Length > 0)
                {
                    ReflectionInvoker.TryInvokeBestMatch(
                        apfFactory,
                        instance: null,
                        "Initialize",
                        actions,
                        settings.ApfInitializeArguments.Cast<object?>().ToArray());
                }
            }
            catch (Exception ex)
            {
                return Task.FromResult(RunResult.Error(
                    $"Live mode reached the Aurora package but failed during setup: {ex.Message}"));
            }

            var contents = File.ReadAllText(settings.InputPath);
            var summary = EdiInspector.Inspect(contents);
            var issues = new List<ValidationIssue>
            {
                new("Info", "Aurora reflection mode verified package entry points, but parse/validator invocation remains environment-specific."),
            };

            var notes = new List<string>
            {
                "This sample intentionally avoids embedding any private setup code or internal validator selection logic.",
                $"Resolved Aurora assembly: {assembly.GetName().Name}.",
            };
            notes.AddRange(actions.Select(action => $"Invoked {action}."));

            return Task.FromResult(RunResult.Success("live", settings.InputPath, summary, issues, notes));
        }

        private static Assembly? TryLoadAuroraAssembly()
        {
            try
            {
                return AppDomain.CurrentDomain
                    .GetAssemblies()
                    .FirstOrDefault(assembly => string.Equals(
                        assembly.GetName().Name,
                        "HIPAAsuite.AuroraParser",
                        StringComparison.OrdinalIgnoreCase))
                    ?? Assembly.Load("HIPAAsuite.AuroraParser");
            }
            catch
            {
                return null;
            }
        }
    }

    private sealed record RunResult(
        bool IsSuccess,
        int ExitCode,
        string Mode,
        string? InputPath,
        EdiSummary? Summary,
        IReadOnlyList<ValidationIssue> Issues,
        IReadOnlyList<string> Notes,
        string? ErrorMessage)
    {
        public static RunResult Success(
            string mode,
            string inputPath,
            EdiSummary summary,
            IReadOnlyList<ValidationIssue> issues,
            IReadOnlyList<string> notes)
            => new(true, 0, mode, inputPath, summary, issues, notes, null);

        public static RunResult Error(string errorMessage)
            => new(false, 1, "n/a", null, null, Array.Empty<ValidationIssue>(), Array.Empty<string>(), errorMessage);

        public void WriteToConsole()
        {
            if (!IsSuccess)
            {
                Console.Error.WriteLine(ErrorMessage);
                return;
            }

            Console.WriteLine($"Mode: {Mode}");
            Console.WriteLine($"Input: {InputPath}");
            Console.WriteLine($"Interchanges: {Summary!.InterchangeCount}");
            Console.WriteLine($"Functional Groups: {Summary.FunctionalGroupCount}");
            Console.WriteLine($"Transaction Sets: {Summary.TransactionSetCount}");
            Console.WriteLine($"Segments: {Summary.SegmentCount}");

            if (Issues.Count == 0)
            {
                Console.WriteLine("Validation: no issues");
            }
            else
            {
                Console.WriteLine($"Validation: {Issues.Count} issue(s)");
                foreach (var issue in Issues)
                {
                    Console.WriteLine($"  [{issue.Severity}] {issue.Message}");
                }
            }

            foreach (var note in Notes)
            {
                Console.WriteLine($"Note: {note}");
            }
        }
    }

    private sealed record EdiSummary(
        int InterchangeCount,
        int FunctionalGroupCount,
        int TransactionSetCount,
        int SegmentCount,
        string SegmentTerminator);

    private sealed record ValidationIssue(string Severity, string Message);

    private static class EdiInspector
    {
        public static EdiSummary Inspect(string contents)
        {
            var trimmed = contents.Trim();
            var segmentTerminator = trimmed.Contains('~') ? "~" : Environment.NewLine;
            var rawSegments = segmentTerminator == "~"
                ? trimmed.Split('~', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                : trimmed.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            var segments = rawSegments
                .Select(segment => segment.Trim())
                .Where(segment => !string.IsNullOrWhiteSpace(segment))
                .ToArray();

            return new EdiSummary(
                InterchangeCount: segments.Count(segment => segment.StartsWith("ISA", StringComparison.OrdinalIgnoreCase)),
                FunctionalGroupCount: segments.Count(segment => segment.StartsWith("GS", StringComparison.OrdinalIgnoreCase)),
                TransactionSetCount: segments.Count(segment => segment.StartsWith("ST", StringComparison.OrdinalIgnoreCase)),
                SegmentCount: segments.Length,
                SegmentTerminator: segmentTerminator);
        }
    }

    private static class DemoValidator
    {
        public static IReadOnlyList<ValidationIssue> Validate(EdiSummary summary)
        {
            var issues = new List<ValidationIssue>();

            if (summary.InterchangeCount != 1)
            {
                issues.Add(new ValidationIssue("Error", "Expected one ISA interchange envelope in the sample input."));
            }

            if (summary.FunctionalGroupCount < 1)
            {
                issues.Add(new ValidationIssue("Error", "Expected at least one GS functional group."));
            }

            if (summary.TransactionSetCount < 1)
            {
                issues.Add(new ValidationIssue("Error", "Expected at least one ST transaction set."));
            }

            if (summary.SegmentCount < 10)
            {
                issues.Add(new ValidationIssue("Warning", "Sample payload is unusually short for a realistic parse/validate walkthrough."));
            }

            return issues;
        }
    }

    private static class ExampleConfigWriter
    {
        public static async Task WriteAsync(string workingDirectory)
        {
            var path = Path.Combine(workingDirectory, ExampleConfigFileName);
            await File.WriteAllTextAsync(path, """
{
  "Aurora": {
    "Mode": "demo",
    "InputPath": "Samples/sample-837.synthetic.edi",
    "LicenseValueEnvVar": "AURORA_LICENSE_KEY",
    "LicenseValueSecondaryEnvVar": "AURORA_LICENSE_NAME",
    "ApfInitializeArguments": []
  }
}
""").ConfigureAwait(false);
        }
    }

    private sealed class ConfigFile
    {
        public AuroraConfig? Aurora { get; init; }
    }

    private sealed class AuroraConfig
    {
        public string? Mode { get; init; }
        public string? InputPath { get; init; }
        public string? LicenseValueEnvVar { get; init; }
        public string? LicenseValueSecondaryEnvVar { get; init; }
        public string[]? ApfInitializeArguments { get; init; }
    }

    private static class ArgumentParser
    {
        public static Dictionary<string, string> Parse(string[] args)
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            for (var index = 0; index < args.Length; index++)
            {
                var current = args[index];
                if (!current.StartsWith("--", StringComparison.Ordinal))
                {
                    continue;
                }

                var key = current[2..];
                if (index == args.Length - 1 || args[index + 1].StartsWith("--", StringComparison.Ordinal))
                {
                    values[key] = "true";
                    continue;
                }

                values[key] = args[index + 1];
                index++;
            }

            return values;
        }
    }

    private static class TypeLocator
    {
        public static Type? FindBySimpleName(Assembly assembly, string simpleName)
            => assembly.GetTypes().FirstOrDefault(type => string.Equals(type.Name, simpleName, StringComparison.Ordinal));
    }

    private static class ReflectionInvoker
    {
        public static void TryInvokeBestMatch(
            Type type,
            object? instance,
            string methodName,
            List<string> actions,
            params object?[] suppliedValues)
        {
            var methods = type
                .GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance)
                .Where(method => string.Equals(method.Name, methodName, StringComparison.Ordinal))
                .OrderBy(method => method.GetParameters().Length)
                .ToArray();

            foreach (var method in methods)
            {
                var parameters = method.GetParameters();
                var candidateArgs = BuildArguments(parameters, suppliedValues);
                if (candidateArgs is null)
                {
                    continue;
                }

                method.Invoke(instance, candidateArgs);
                actions.Add($"{type.Name}.{method.Name}({parameters.Length} parameter(s))");
                return;
            }

            actions.Add($"{type.Name}.{methodName} skipped: no compatible overload found");
        }

        private static object?[]? BuildArguments(ParameterInfo[] parameters, object?[] suppliedValues)
        {
            if (parameters.Length == 0)
            {
                return Array.Empty<object?>();
            }

            if (parameters.Length == 1 && parameters[0].ParameterType == typeof(string[]))
            {
                return [suppliedValues.OfType<string>().ToArray()];
            }

            var values = suppliedValues.Where(value => value is not null).ToArray();
            if (values.Length < parameters.Length)
            {
                return null;
            }

            var args = new object?[parameters.Length];
            for (var i = 0; i < parameters.Length; i++)
            {
                if (!parameters[i].ParameterType.IsInstanceOfType(values[i]) &&
                    !(parameters[i].ParameterType == typeof(string) && values[i] is string))
                {
                    return null;
                }

                args[i] = values[i];
            }

            return args;
        }
    }

    private static class JsonOptions
    {
        public static readonly JsonSerializerOptions Default = new()
        {
            PropertyNameCaseInsensitive = true,
            WriteIndented = true
        };
    }
}
