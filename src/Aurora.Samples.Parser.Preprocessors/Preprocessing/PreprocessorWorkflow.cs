namespace Aurora.Samples.Parser.Preprocessors.Preprocessing;

internal sealed class PreprocessorWorkflow
{
    private readonly X12SampleParser _parser = new();

    public WorkflowResult BatchTransactions(string inputPath, string outputPath, int batchSize)
    {
        var documents = LoadDocuments(inputPath);
        Directory.CreateDirectory(outputPath);

        var transactions = documents.SelectMany(document => document.Transactions.Select(transaction => (document, transaction))).ToList();
        var outputFiles = new List<string>();

        for (var index = 0; index < transactions.Count; index += batchSize)
        {
            var batch = transactions.Skip(index).Take(batchSize).ToList();
            var template = batch[0].document;
            var fileName = $"batch-{(index / batchSize) + 1:000}.x12";
            var destination = Path.Combine(outputPath, fileName);
            File.WriteAllText(destination, template.Render(batch.Select(item => item.transaction).ToList()));
            outputFiles.Add(destination);
        }

        return new WorkflowResult
        {
            CommandName = "batch",
            InputFileCount = documents.Count,
            TransactionCount = transactions.Count,
            OutputFileCount = outputFiles.Count,
            Messages = outputFiles.Select(path => $"Wrote {path}").ToArray()
        };
    }

    public WorkflowResult SplitAndSortTransactions(string inputPath, string outputPath, string sortKey)
    {
        var documents = LoadDocuments(inputPath);
        var compliantFolder = Path.Combine(outputPath, "compliant");
        var nonCompliantFolder = Path.Combine(outputPath, "non-compliant");
        Directory.CreateDirectory(compliantFolder);
        Directory.CreateDirectory(nonCompliantFolder);

        var written = new List<string>();
        var compliant = 0;
        var nonCompliant = 0;

        foreach (var item in documents
                     .SelectMany(document => document.Transactions.Select(transaction => (document, transaction)))
                     .OrderBy(item => ResolveSortValue(item.transaction, sortKey), StringComparer.OrdinalIgnoreCase)
                     .ThenBy(item => item.transaction.ControlNumber, StringComparer.OrdinalIgnoreCase))
        {
            var isCompliant = EvaluateCompliance(item.transaction);
            var folder = isCompliant ? compliantFolder : nonCompliantFolder;
            var sortValue = SanitizeFileToken(ResolveSortValue(item.transaction, sortKey));
            var transactionId = SanitizeFileToken(item.transaction.ControlNumber);
            var destination = Path.Combine(folder, $"{sortValue}_{transactionId}.x12");

            File.WriteAllText(destination, item.document.Render(new[] { item.transaction }));
            written.Add(destination);

            if (isCompliant)
            {
                compliant++;
            }
            else
            {
                nonCompliant++;
            }
        }

        return new WorkflowResult
        {
            CommandName = "split-sort",
            InputFileCount = documents.Count,
            TransactionCount = compliant + nonCompliant,
            OutputFileCount = written.Count,
            CompliantCount = compliant,
            NonCompliantCount = nonCompliant,
            Messages = written.Select(path => $"Wrote {path}").ToArray()
        };
    }

    public WorkflowResult SplitLoops(string inputPath, string outputPath, string loopId, int maxPerFile)
    {
        if (!loopId.Equals("2300", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("This public sample supports loop splitting only for loop 2300 claim segments.");
        }

        var documents = LoadDocuments(inputPath);
        Directory.CreateDirectory(outputPath);
        var outputs = new List<string>();

        foreach (var (document, transaction) in documents.SelectMany(document => document.Transactions.Select(transaction => (document, transaction))))
        {
            var loopGroups = SplitClaimLoops(transaction.DetailSegments);
            if (loopGroups.Count == 0)
            {
                continue;
            }

            for (var index = 0; index < loopGroups.Count; index += maxPerFile)
            {
                var chunk = loopGroups.Skip(index).Take(maxPerFile).SelectMany(group => group).ToList();
                var sequence = (index / maxPerFile) + 1;
                var splitTransaction = new X12Transaction
                {
                    TransactionSetId = transaction.TransactionSetId,
                    ControlNumber = $"{transaction.ControlNumber}{sequence:00}",
                    HeaderSegments = CloneSegments(transaction.HeaderSegments),
                    DetailSegments = CloneSegments(chunk)
                };

                var destination = Path.Combine(outputPath, $"loop2300_{transaction.ControlNumber}_{sequence:000}.x12");
                File.WriteAllText(destination, document.Render(new[] { splitTransaction }));
                outputs.Add(destination);
            }
        }

        return new WorkflowResult
        {
            CommandName = "split-loop",
            InputFileCount = documents.Count,
            TransactionCount = documents.Sum(document => document.Transactions.Count),
            OutputFileCount = outputs.Count,
            Messages = outputs.Select(path => $"Wrote {path}").ToArray()
        };
    }

    private List<X12Document> LoadDocuments(string inputPath)
    {
        if (File.Exists(inputPath))
        {
            return new List<X12Document> { _parser.Parse(inputPath) };
        }

        if (Directory.Exists(inputPath))
        {
            var files = Directory
                .EnumerateFiles(inputPath, "*.x12", SearchOption.TopDirectoryOnly)
                .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (files.Count == 0)
            {
                throw new ArgumentException($"Directory '{inputPath}' does not contain any .x12 files.");
            }

            return files.Select(_parser.Parse).ToList();
        }

        throw new ArgumentException($"Input path '{inputPath}' does not exist.");
    }

    private static string ResolveSortValue(X12Transaction transaction, string sortKey)
    {
        return sortKey.ToLowerInvariant() switch
        {
            "bht03" => transaction.GetValue("BHT", 2),
            "st02" => transaction.ControlNumber,
            "clm01" => transaction.DetailSegments.FirstOrDefault(segment => segment.Id.Equals("CLM", StringComparison.OrdinalIgnoreCase))?.GetElement(0) ?? string.Empty,
            _ => throw new ArgumentException($"Unsupported --sort-key '{sortKey}'. Use bht03, st02, or clm01.")
        };
    }

    private static bool EvaluateCompliance(X12Transaction transaction)
    {
        return !string.IsNullOrWhiteSpace(transaction.ControlNumber)
               && !string.IsNullOrWhiteSpace(transaction.GetValue("BHT", 2))
               && transaction.HasSegment("CLM");
    }

    private static List<List<X12Segment>> SplitClaimLoops(IReadOnlyList<X12Segment> detailSegments)
    {
        var groups = new List<List<X12Segment>>();
        List<X12Segment>? current = null;

        foreach (var segment in detailSegments)
        {
            if (segment.Id.Equals("CLM", StringComparison.OrdinalIgnoreCase))
            {
                current = new List<X12Segment>();
                groups.Add(current);
            }

            current ??= new List<X12Segment>();
            if (groups.Count == 0)
            {
                groups.Add(current);
            }

            current.Add(segment);
        }

        return groups.Where(group => group.Any(segment => segment.Id.Equals("CLM", StringComparison.OrdinalIgnoreCase))).ToList();
    }

    private static List<X12Segment> CloneSegments(IEnumerable<X12Segment> segments)
    {
        return segments.Select(segment => new X12Segment(segment.Id, segment.Elements.ToArray())).ToList();
    }

    private static string SanitizeFileToken(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "unspecified";
        }

        var cleaned = new string(value
            .Select(ch => Path.GetInvalidFileNameChars().Contains(ch) ? '_' : ch)
            .ToArray());

        return cleaned.Replace(' ', '_');
    }
}
