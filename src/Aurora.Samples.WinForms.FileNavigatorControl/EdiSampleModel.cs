using System.Reflection;
using System.Text;

namespace Aurora.Samples.WinForms.FileNavigatorControl;

internal sealed record ValidationIssue(string Severity, int LineNumber, string Message);

internal sealed class EdiSegment
{
    public required string Id { get; init; }

    public required string RawText { get; init; }

    public required int LineNumber { get; init; }

    public required IReadOnlyList<string> Elements { get; init; }
}

internal sealed class EdiNavigationNode
{
    public EdiNavigationNode(string label, int lineNumber)
    {
        Label = label;
        LineNumber = lineNumber;
    }

    public string Label { get; }

    public int LineNumber { get; }

    public List<EdiNavigationNode> Children { get; } = [];
}

internal sealed class ParsedEdiDocument
{
    public required string SourcePath { get; init; }

    public required string SourceText { get; init; }

    public required IReadOnlyList<string> SourceLines { get; init; }

    public required IReadOnlyList<EdiSegment> Segments { get; init; }

    public required IReadOnlyList<ValidationIssue> Issues { get; init; }

    public required IReadOnlyList<EdiNavigationNode> HierarchicalNodes { get; init; }

    public required IReadOnlyList<EdiNavigationNode> FlatNodes { get; init; }

    public int TransactionCount => Segments.Count(segment => segment.Id == "ST");
}

internal static class EdiSampleLoader
{
    public static ParsedEdiDocument Load(string path)
    {
        var sourceText = File.ReadAllText(path);
        var sourceLines = File.ReadAllLines(path);
        var segments = ParseSegments(sourceLines);
        var issues = Validate(segments);
        return new ParsedEdiDocument
        {
            SourcePath = path,
            SourceText = sourceText,
            SourceLines = sourceLines,
            Segments = segments,
            Issues = issues,
            HierarchicalNodes = BuildHierarchicalNodes(segments),
            FlatNodes = BuildFlatNodes(segments)
        };
    }

    private static IReadOnlyList<EdiSegment> ParseSegments(IReadOnlyList<string> sourceLines)
    {
        var segments = new List<EdiSegment>();

        for (var index = 0; index < sourceLines.Count; index++)
        {
            var line = sourceLines[index].Trim();
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            foreach (var rawSegment in SplitLineIntoSegments(line))
            {
                var cleaned = rawSegment.Trim();
                if (cleaned.Length == 0)
                {
                    continue;
                }

                var elements = cleaned.Split('*');
                segments.Add(new EdiSegment
                {
                    Id = elements[0],
                    RawText = cleaned,
                    LineNumber = index + 1,
                    Elements = elements
                });
            }
        }

        return segments;
    }

    private static IReadOnlyList<ValidationIssue> Validate(IReadOnlyList<EdiSegment> segments)
    {
        var issues = new List<ValidationIssue>();

        if (segments.Count == 0)
        {
            issues.Add(new ValidationIssue("Error", 1, "The file does not contain any EDI segments."));
            return issues;
        }

        if (!string.Equals(segments.First().Id, "ISA", StringComparison.OrdinalIgnoreCase))
        {
            issues.Add(new ValidationIssue("Error", segments.First().LineNumber, "Expected ISA as the first segment."));
        }

        if (!string.Equals(segments.Last().Id, "IEA", StringComparison.OrdinalIgnoreCase))
        {
            issues.Add(new ValidationIssue("Error", segments.Last().LineNumber, "Expected IEA as the final segment."));
        }

        var openTransaction = false;
        var currentTransactionLine = 0;
        var currentTransactionHasClaim = false;

        foreach (var segment in segments)
        {
            if (segment.Id == "ST")
            {
                if (openTransaction)
                {
                    issues.Add(new ValidationIssue("Error", segment.LineNumber, "Encountered ST before the previous transaction closed with SE."));
                }

                openTransaction = true;
                currentTransactionLine = segment.LineNumber;
                currentTransactionHasClaim = false;
            }
            else if (segment.Id == "CLM")
            {
                currentTransactionHasClaim = true;
            }
            else if (segment.Id == "SE")
            {
                if (!openTransaction)
                {
                    issues.Add(new ValidationIssue("Error", segment.LineNumber, "Encountered SE without a matching ST."));
                }
                else if (!currentTransactionHasClaim)
                {
                    issues.Add(new ValidationIssue("Warning", currentTransactionLine, "Transaction does not contain a CLM segment."));
                }

                openTransaction = false;
                currentTransactionLine = 0;
                currentTransactionHasClaim = false;
            }
        }

        if (openTransaction)
        {
            issues.Add(new ValidationIssue("Error", currentTransactionLine, "The final transaction is missing its SE trailer."));
        }

        if (!segments.Any(segment => segment.Id == "BHT"))
        {
            issues.Add(new ValidationIssue("Warning", 1, "No BHT segment was found in the sample payload."));
        }

        return issues;
    }

    private static IReadOnlyList<EdiNavigationNode> BuildHierarchicalNodes(IReadOnlyList<EdiSegment> segments)
    {
        var roots = new List<EdiNavigationNode>();
        EdiNavigationNode? interchangeNode = null;
        EdiNavigationNode? groupNode = null;
        EdiNavigationNode? transactionNode = null;

        foreach (var segment in segments)
        {
            switch (segment.Id)
            {
                case "ISA":
                    interchangeNode = new EdiNavigationNode(BuildSegmentLabel(segment), segment.LineNumber);
                    roots.Add(interchangeNode);
                    groupNode = null;
                    transactionNode = null;
                    break;
                case "GS":
                    groupNode = new EdiNavigationNode(BuildSegmentLabel(segment), segment.LineNumber);
                    (interchangeNode ?? EnsureRoot(roots, segment)).Children.Add(groupNode);
                    transactionNode = null;
                    break;
                case "ST":
                    transactionNode = new EdiNavigationNode(BuildTransactionLabel(segment), segment.LineNumber);
                    (groupNode ?? interchangeNode ?? EnsureRoot(roots, segment)).Children.Add(transactionNode);
                    break;
                default:
                    var parent = transactionNode ?? groupNode ?? interchangeNode ?? EnsureRoot(roots, segment);
                    parent.Children.Add(new EdiNavigationNode(BuildSegmentLabel(segment), segment.LineNumber));
                    if (segment.Id is "SE" or "GE")
                    {
                        if (segment.Id == "SE")
                        {
                            transactionNode = null;
                        }
                        else
                        {
                            groupNode = null;
                            transactionNode = null;
                        }
                    }
                    else if (segment.Id == "IEA")
                    {
                        interchangeNode = null;
                        groupNode = null;
                        transactionNode = null;
                    }

                    break;
            }
        }

        return roots;

        static EdiNavigationNode EnsureRoot(List<EdiNavigationNode> roots, EdiSegment segment)
        {
            var root = new EdiNavigationNode("Document", segment.LineNumber);
            roots.Add(root);
            return root;
        }
    }

    private static IReadOnlyList<EdiNavigationNode> BuildFlatNodes(IReadOnlyList<EdiSegment> segments)
        => segments
            .Select(segment => new EdiNavigationNode(BuildSegmentLabel(segment), segment.LineNumber))
            .ToList();

    private static IEnumerable<string> SplitLineIntoSegments(string line)
    {
        if (!line.Contains('~'))
        {
            yield return line;
            yield break;
        }

        foreach (var segment in line.Split('~', StringSplitOptions.RemoveEmptyEntries))
        {
            yield return segment;
        }
    }

    private static string BuildSegmentLabel(EdiSegment segment)
    {
        var summary = segment.Elements.Count > 1
            ? string.Join(" | ", segment.Elements.Skip(1).Take(2).Where(value => value.Length > 0))
            : "segment";

        return $"L{segment.LineNumber:000} {segment.Id}  {summary}";
    }

    private static string BuildTransactionLabel(EdiSegment segment)
    {
        var code = segment.Elements.ElementAtOrDefault(1) ?? "unknown";
        var control = segment.Elements.ElementAtOrDefault(2) ?? "n/a";
        return $"L{segment.LineNumber:000} ST {code}  Control {control}";
    }
}

internal static class SourceTextFormatter
{
    public static string BuildDisplayText(IReadOnlyList<string> sourceLines)
    {
        var builder = new StringBuilder();

        for (var index = 0; index < sourceLines.Count; index++)
        {
            builder.Append(index + 1);
            builder.Append(" | ");
            builder.AppendLine(sourceLines[index]);
        }

        return builder.ToString();
    }
}

internal static class ReflectionHelpers
{
    public static Assembly? TryLoadAssembly(string assemblyName)
    {
        try
        {
            return AppDomain.CurrentDomain
                .GetAssemblies()
                .FirstOrDefault(assembly => string.Equals(
                    assembly.GetName().Name,
                    assemblyName,
                    StringComparison.OrdinalIgnoreCase))
                ?? Assembly.Load(assemblyName);
        }
        catch
        {
            return null;
        }
    }
}
