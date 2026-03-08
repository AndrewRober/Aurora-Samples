using System.Collections.ObjectModel;

namespace Aurora.Samples.WinForms.InformationPanelControl;

internal sealed record SampleEdiDocument(
    string SourcePath,
    IReadOnlyList<LoopSelection> Loops,
    IReadOnlyList<ValidationIssue> Issues,
    int SegmentCount,
    string SegmentTerminator,
    string Mode);

internal sealed record LoopSelection(
    string Id,
    string Name,
    int StartLineNumber,
    IReadOnlyList<SegmentSelection> Segments,
    IReadOnlyDictionary<string, string> Metadata,
    object? AuroraLoopStandard = null);

internal sealed record SegmentSelection(
    string Id,
    string Description,
    int LineNumber,
    string RawText,
    IReadOnlyList<string> Elements,
    IReadOnlyDictionary<string, string> Metadata,
    object? AuroraSegmentStandard = null);

internal sealed record SelectionItem(LoopSelection Loop, SegmentSelection? Segment)
{
    public override string ToString()
        => Segment is null
            ? $"{Loop.Id} {Loop.Name}"
            : $"{Segment.Id} line {Segment.LineNumber}";
}

internal sealed record ValidationIssue(string Severity, int? LineNumber, string Message)
{
    public override string ToString()
        => LineNumber is null
            ? $"[{Severity}] {Message}"
            : $"[{Severity}] Line {LineNumber}: {Message}";
}

internal static class SampleEdiLoader
{
    public static SampleEdiDocument Load(string path)
    {
        var contents = File.ReadAllText(path);
        var segmentTerminator = contents.Contains('~') ? "~" : Environment.NewLine;
        var rawSegments = segmentTerminator == "~"
            ? contents.Split('~', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            : contents.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        var segments = rawSegments
            .Select((text, index) => CreateSegment(index + 1, text.Trim()))
            .Where(segment => !string.IsNullOrWhiteSpace(segment.RawText))
            .ToList();

        var loops = BuildLoops(segments);
        var issues = Validate(segments, loops);

        return new SampleEdiDocument(
            SourcePath: path,
            Loops: new ReadOnlyCollection<LoopSelection>(loops),
            Issues: new ReadOnlyCollection<ValidationIssue>(issues),
            SegmentCount: segments.Count,
            SegmentTerminator: segmentTerminator,
            Mode: "demo");
    }

    private static SegmentSelection CreateSegment(int lineNumber, string rawText)
    {
        var elements = rawText.Split('*').Select(static part => part.Trim()).ToArray();
        var id = elements.FirstOrDefault() ?? "UNK";
        var metadata = BuildSegmentMetadata(id, lineNumber, rawText, elements);

        return new SegmentSelection(
            Id: id,
            Description: DescribeSegment(id),
            LineNumber: lineNumber,
            RawText: rawText,
            Elements: elements,
            Metadata: metadata);
    }

    private static List<LoopSelection> BuildLoops(IReadOnlyList<SegmentSelection> segments)
    {
        var loops = new List<LoopSelection>();
        var envelopeSegments = new List<SegmentSelection>();
        LoopBuilder? currentLoop = null;
        var loopOrdinalByBaseId = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (var segment in segments)
        {
            if (segment.Id.Equals("HL", StringComparison.OrdinalIgnoreCase))
            {
                if (currentLoop is not null)
                {
                    loops.Add(currentLoop.Build());
                }

                var baseId = ClassifyLoopId(segment);
                loopOrdinalByBaseId.TryGetValue(baseId, out var currentOrdinal);
                currentOrdinal++;
                loopOrdinalByBaseId[baseId] = currentOrdinal;

                currentLoop = new LoopBuilder(
                    id: $"{baseId}-{currentOrdinal}",
                    name: ClassifyLoopName(segment),
                    startLineNumber: segment.LineNumber);
            }

            if (currentLoop is null)
            {
                envelopeSegments.Add(segment);
                continue;
            }

            currentLoop.Segments.Add(segment);
        }

        if (envelopeSegments.Count > 0)
        {
            loops.Insert(0, new LoopBuilder("Envelope", "ISA/GS/ST envelope", envelopeSegments[0].LineNumber)
            {
                Segments = envelopeSegments
            }.Build());
        }

        if (currentLoop is not null)
        {
            loops.Add(currentLoop.Build());
        }

        return loops;
    }

    private static List<ValidationIssue> Validate(IReadOnlyList<SegmentSelection> segments, IReadOnlyList<LoopSelection> loops)
    {
        var issues = new List<ValidationIssue>();

        if (!segments.Any(static segment => segment.Id.Equals("ISA", StringComparison.OrdinalIgnoreCase)))
        {
            issues.Add(new ValidationIssue("Error", 1, "Expected an ISA interchange header."));
        }

        if (!segments.Any(static segment => segment.Id.Equals("IEA", StringComparison.OrdinalIgnoreCase)))
        {
            issues.Add(new ValidationIssue("Error", null, "Expected an IEA interchange trailer."));
        }

        if (!segments.Any(static segment => segment.Id.Equals("GS", StringComparison.OrdinalIgnoreCase)))
        {
            issues.Add(new ValidationIssue("Error", null, "Expected at least one GS functional group header."));
        }

        if (!segments.Any(static segment => segment.Id.Equals("ST", StringComparison.OrdinalIgnoreCase)))
        {
            issues.Add(new ValidationIssue("Error", null, "Expected at least one ST transaction set header."));
        }

        if (!loops.Any(static loop => loop.Id.StartsWith("2000A", StringComparison.OrdinalIgnoreCase)))
        {
            issues.Add(new ValidationIssue("Warning", null, "No billing-provider HL loop was detected."));
        }

        var seSegment = segments.LastOrDefault(static segment => segment.Id.Equals("SE", StringComparison.OrdinalIgnoreCase));
        if (seSegment is not null &&
            seSegment.Elements.Count > 1 &&
            int.TryParse(seSegment.Elements[1], out var declaredCount))
        {
            var stIndex = FindIndex(segments, static segment => segment.Id.Equals("ST", StringComparison.OrdinalIgnoreCase));
            var seIndex = FindLastIndex(segments, static segment => segment.Id.Equals("SE", StringComparison.OrdinalIgnoreCase));
            if (stIndex >= 0 && seIndex >= stIndex)
            {
                var actualCount = seIndex - stIndex + 1;
                if (actualCount != declaredCount)
                {
                    issues.Add(new ValidationIssue(
                        "Error",
                        seSegment.LineNumber,
                        $"SE01 declares {declaredCount} segments but the sample contains {actualCount} between ST and SE."));
                }
            }
        }

        foreach (var loop in loops.Where(static loop => loop.Id.StartsWith("2000", StringComparison.OrdinalIgnoreCase)))
        {
            if (!loop.Segments.Any(static segment => segment.Id.Equals("NM1", StringComparison.OrdinalIgnoreCase)))
            {
                issues.Add(new ValidationIssue("Warning", loop.StartLineNumber, $"{loop.Id} does not contain an NM1 segment."));
            }
        }

        return issues;
    }

    private static Dictionary<string, string> BuildSegmentMetadata(
        string id,
        int lineNumber,
        string rawText,
        IReadOnlyList<string> elements)
    {
        var metadata = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Segment Id"] = id,
            ["Description"] = DescribeSegment(id),
            ["Line Number"] = lineNumber.ToString(),
            ["Element Count"] = Math.Max(0, elements.Count - 1).ToString(),
            ["Preview"] = rawText.Length > 96 ? $"{rawText[..96]}..." : rawText
        };

        if (id.Equals("HL", StringComparison.OrdinalIgnoreCase))
        {
            metadata["HL01"] = GetElement(elements, 1);
            metadata["HL02"] = GetElement(elements, 2);
            metadata["HL03"] = GetElement(elements, 3);
            metadata["HL04"] = GetElement(elements, 4);
        }

        if (id.Equals("NM1", StringComparison.OrdinalIgnoreCase))
        {
            metadata["Entity Type"] = GetElement(elements, 1);
            metadata["Name Last/Org"] = GetElement(elements, 3);
            metadata["Identifier"] = GetElement(elements, 9);
        }

        if (id.Equals("CLM", StringComparison.OrdinalIgnoreCase))
        {
            metadata["Claim Number"] = GetElement(elements, 1);
            metadata["Amount"] = GetElement(elements, 2);
        }

        return metadata;
    }

    private static string ClassifyLoopId(SegmentSelection segment)
        => GetElement(segment.Elements, 3) switch
        {
            "20" => "2000A",
            "21" => "2000B",
            "22" => "2000B",
            "23" => "2000C",
            _ => "2000X"
        };

    private static string ClassifyLoopName(SegmentSelection segment)
        => GetElement(segment.Elements, 3) switch
        {
            "20" => "Billing provider hierarchy",
            "21" => "Information receiver hierarchy",
            "22" => "Subscriber hierarchy",
            "23" => "Dependent hierarchy",
            _ => "Hierarchy loop"
        };

    private static string DescribeSegment(string id)
        => id.ToUpperInvariant() switch
        {
            "ISA" => "Interchange control header",
            "GS" => "Functional group header",
            "ST" => "Transaction set header",
            "BHT" => "Beginning of hierarchical transaction",
            "HL" => "Hierarchical level",
            "NM1" => "Individual or organizational name",
            "N3" => "Address information",
            "N4" => "Geographic location",
            "REF" => "Reference information",
            "SBR" => "Subscriber information",
            "DMG" => "Demographic information",
            "CLM" => "Claim information",
            "HI" => "Health care diagnosis code",
            "LX" => "Service line number",
            "SV1" => "Professional service",
            "DTP" => "Date or time period",
            "SE" => "Transaction set trailer",
            "GE" => "Functional group trailer",
            "IEA" => "Interchange control trailer",
            _ => "Segment"
        };

    private static string GetElement(IReadOnlyList<string> elements, int index)
        => index >= 0 && index < elements.Count ? elements[index] : string.Empty;

    private static int FindIndex(IReadOnlyList<SegmentSelection> segments, Func<SegmentSelection, bool> predicate)
    {
        for (var i = 0; i < segments.Count; i++)
        {
            if (predicate(segments[i]))
            {
                return i;
            }
        }

        return -1;
    }

    private static int FindLastIndex(IReadOnlyList<SegmentSelection> segments, Func<SegmentSelection, bool> predicate)
    {
        for (var i = segments.Count - 1; i >= 0; i--)
        {
            if (predicate(segments[i]))
            {
                return i;
            }
        }

        return -1;
    }

    private sealed class LoopBuilder(string id, string name, int startLineNumber)
    {
        public List<SegmentSelection> Segments { get; set; } = new();

        public LoopSelection Build()
        {
            var metadata = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Loop Id"] = id,
                ["Description"] = name,
                ["Start Line"] = startLineNumber.ToString(),
                ["Segment Count"] = Segments.Count.ToString(),
                ["First Segment"] = Segments.FirstOrDefault()?.Id ?? string.Empty
            };

            var subscriber = Segments.FirstOrDefault(static segment =>
                segment.Id.Equals("NM1", StringComparison.OrdinalIgnoreCase) &&
                segment.Elements.Count > 1 &&
                string.Equals(segment.Elements[1], "IL", StringComparison.OrdinalIgnoreCase));

            if (subscriber is not null)
            {
                metadata["Subscriber"] = subscriber.Metadata.TryGetValue("Name Last/Org", out var nameValue)
                    ? nameValue
                    : subscriber.RawText;
            }

            return new LoopSelection(id, name, startLineNumber, Segments.ToArray(), metadata);
        }
    }
}
