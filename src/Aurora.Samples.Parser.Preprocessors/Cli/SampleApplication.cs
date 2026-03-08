using Aurora.Samples.Parser.Preprocessors.Preprocessing;

namespace Aurora.Samples.Parser.Preprocessors.Cli;

internal sealed class SampleApplication
{
    private readonly PreprocessorWorkflow _workflow = new();

    public int Run(string[] args)
    {
        if (args.Length == 0 || IsHelp(args[0]))
        {
            PrintUsage();
            return 0;
        }

        try
        {
            var command = args[0].ToLowerInvariant();
            var options = CommandOptions.Parse(args.Skip(1).ToArray());

            return command switch
            {
                "batch" => RunBatch(options),
                "split-sort" => RunSplitSort(options),
                "split-loop" => RunSplitLoop(options),
                _ => Fail($"Unknown command '{args[0]}'.")
            };
        }
        catch (ArgumentException ex)
        {
            return Fail(ex.Message);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Unhandled error: {ex.Message}");
            return 1;
        }
    }

    private static bool IsHelp(string value)
    {
        return value is "-h" or "--help" or "help";
    }

    private int RunBatch(CommandOptions options)
    {
        var inputPath = options.RequirePath("input");
        var outputPath = options.RequirePath("output");
        var batchSize = options.GetInt("batch-size", 2);

        if (batchSize <= 0)
        {
            throw new ArgumentException("--batch-size must be greater than 0.");
        }

        var result = _workflow.BatchTransactions(inputPath, outputPath, batchSize);
        WriteSummary(result);
        return 0;
    }

    private int RunSplitSort(CommandOptions options)
    {
        var inputPath = options.RequirePath("input");
        var outputPath = options.RequirePath("output");
        var sortKey = options.GetString("sort-key", "bht03");

        var result = _workflow.SplitAndSortTransactions(inputPath, outputPath, sortKey);
        WriteSummary(result);
        return 0;
    }

    private int RunSplitLoop(CommandOptions options)
    {
        var inputPath = options.RequirePath("input");
        var outputPath = options.RequirePath("output");
        var loopId = options.GetString("loop", "2300");
        var maxPerFile = options.GetInt("max-per-file", 1);

        if (maxPerFile <= 0)
        {
            throw new ArgumentException("--max-per-file must be greater than 0.");
        }

        var result = _workflow.SplitLoops(inputPath, outputPath, loopId, maxPerFile);
        WriteSummary(result);
        return 0;
    }

    private static void WriteSummary(WorkflowResult result)
    {
        Console.WriteLine($"Command: {result.CommandName}");
        Console.WriteLine($"Input files: {result.InputFileCount}");
        Console.WriteLine($"Transactions read: {result.TransactionCount}");
        Console.WriteLine($"Outputs written: {result.OutputFileCount}");

        if (result.CompliantCount > 0 || result.NonCompliantCount > 0)
        {
            Console.WriteLine($"Compliant: {result.CompliantCount}");
            Console.WriteLine($"Non-compliant: {result.NonCompliantCount}");
        }

        foreach (var line in result.Messages)
        {
            Console.WriteLine(line);
        }
    }

    private static int Fail(string message)
    {
        Console.Error.WriteLine(message);
        Console.Error.WriteLine();
        PrintUsage();
        return 1;
    }

    private static void PrintUsage()
    {
        Console.WriteLine("Aurora.Samples.Parser.Preprocessors");
        Console.WriteLine("Public-safe preprocessing workflows inspired by Aurora parser usage.");
        Console.WriteLine();
        Console.WriteLine("Commands:");
        Console.WriteLine("  batch --input <file|folder> --output <folder> [--batch-size 2]");
        Console.WriteLine("  split-sort --input <file|folder> --output <folder> [--sort-key bht03]");
        Console.WriteLine("  split-loop --input <file|folder> --output <folder> [--loop 2300] [--max-per-file 1]");
        Console.WriteLine();
        Console.WriteLine("Try the included sample:");
        Console.WriteLine(@"  dotnet run --project .\src\Aurora.Samples.Parser.Preprocessors -- batch --input .\src\Aurora.Samples.Parser.Preprocessors\SampleData --output .\artifacts\batch --batch-size 2");
    }
}
