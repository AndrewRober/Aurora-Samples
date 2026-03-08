namespace Aurora.Samples.Parser.Preprocessors.Preprocessing;

internal sealed class X12SampleParser
{
    public X12Document Parse(string path)
    {
        var content = File.ReadAllText(path).Trim();
        if (string.IsNullOrWhiteSpace(content))
        {
            throw new ArgumentException($"Input file '{path}' is empty.");
        }

        var segmentTerminator = content.Contains('~') ? '~' : '\n';
        var elementSeparator = content.Contains('*') ? '*' : '|';
        var rawSegments = content
            .Split(segmentTerminator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(segment => !string.IsNullOrWhiteSpace(segment))
            .ToList();

        var segments = rawSegments.Select(segment => ParseSegment(segment, elementSeparator)).ToList();
        var transactions = new List<X12Transaction>();
        var headers = new List<X12Segment>();
        var trailers = new List<X12Segment>();

        for (var index = 0; index < segments.Count; index++)
        {
            var segment = segments[index];
            if (segment.Id.Equals("ST", StringComparison.OrdinalIgnoreCase))
            {
                var transactionSegments = new List<X12Segment>();
                index = CollectTransaction(segments, index, transactionSegments);
                transactions.Add(BuildTransaction(transactionSegments));
                continue;
            }

            if (transactions.Count == 0)
            {
                headers.Add(segment);
            }
            else
            {
                trailers.Add(segment);
            }
        }

        return new X12Document
        {
            SourceName = Path.GetFileNameWithoutExtension(path),
            ElementSeparator = elementSeparator,
            SegmentTerminator = segmentTerminator,
            InterchangeHeaderSegments = headers,
            InterchangeTrailerSegments = trailers,
            Transactions = transactions
        };
    }

    private static int CollectTransaction(IReadOnlyList<X12Segment> segments, int startIndex, List<X12Segment> transactionSegments)
    {
        for (var index = startIndex; index < segments.Count; index++)
        {
            var segment = segments[index];
            if (segment.Id.Equals("SE", StringComparison.OrdinalIgnoreCase))
            {
                return index;
            }

            transactionSegments.Add(segment);
        }

        throw new ArgumentException("Encountered ST segment without a matching SE segment.");
    }

    private static X12Transaction BuildTransaction(List<X12Segment> segments)
    {
        if (segments.Count == 0 || !segments[0].Id.Equals("ST", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Transaction does not start with ST.");
        }

        var detailStart = segments.FindIndex(s => s.Id.Equals("CLM", StringComparison.OrdinalIgnoreCase));
        if (detailStart < 0)
        {
            detailStart = segments.Count;
        }

        return new X12Transaction
        {
            TransactionSetId = segments[0].GetElement(0),
            ControlNumber = segments[0].GetElement(1),
            HeaderSegments = segments.Take(detailStart).ToList(),
            DetailSegments = segments.Skip(detailStart).ToList()
        };
    }

    private static X12Segment ParseSegment(string rawSegment, char elementSeparator)
    {
        var parts = rawSegment.Split(elementSeparator);
        var id = parts[0].Trim();
        var elements = parts.Skip(1).Select(part => part.Trim()).ToArray();
        return new X12Segment(id, elements);
    }
}
