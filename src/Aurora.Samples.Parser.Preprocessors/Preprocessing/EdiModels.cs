namespace Aurora.Samples.Parser.Preprocessors.Preprocessing;

internal sealed record X12Segment(string Id, IReadOnlyList<string> Elements)
{
    public string GetElement(int index)
    {
        return index >= 0 && index < Elements.Count ? Elements[index] : string.Empty;
    }

    public string ToText(char elementSeparator)
    {
        return string.Join(elementSeparator, new[] { Id }.Concat(Elements));
    }
}

internal sealed class X12Transaction
{
    public required string TransactionSetId { get; init; }

    public required string ControlNumber { get; init; }

    public required List<X12Segment> HeaderSegments { get; init; }

    public required List<X12Segment> DetailSegments { get; init; }

    public string GetValue(string segmentId, int elementIndex)
    {
        var segment = HeaderSegments.Concat(DetailSegments).FirstOrDefault(s => s.Id.Equals(segmentId, StringComparison.OrdinalIgnoreCase));
        return segment?.GetElement(elementIndex) ?? string.Empty;
    }

    public bool HasSegment(string segmentId)
    {
        return HeaderSegments.Concat(DetailSegments).Any(s => s.Id.Equals(segmentId, StringComparison.OrdinalIgnoreCase));
    }
}

internal sealed class X12Document
{
    public required string SourceName { get; init; }

    public required char ElementSeparator { get; init; }

    public required char SegmentTerminator { get; init; }

    public required List<X12Segment> InterchangeHeaderSegments { get; init; }

    public required List<X12Segment> InterchangeTrailerSegments { get; init; }

    public required List<X12Transaction> Transactions { get; init; }

    public string Render(IReadOnlyList<X12Transaction> transactions)
    {
        var segments = new List<X12Segment>();
        segments.AddRange(InterchangeHeaderSegments);
        segments.AddRange(transactions.SelectMany(RenderTransactionSegments));
        segments.AddRange(BuildTrailerSegments(transactions.Count));

        return string.Join(
            SegmentTerminator,
            segments.Select(segment => segment.ToText(ElementSeparator))) + SegmentTerminator + Environment.NewLine;
    }

    private IEnumerable<X12Segment> RenderTransactionSegments(X12Transaction transaction)
    {
        var body = transaction.HeaderSegments.Concat(transaction.DetailSegments).ToList();
        var segmentCount = body.Count + 1;
        var trailer = new X12Segment("SE", new[] { segmentCount.ToString(), transaction.ControlNumber });

        foreach (var segment in body)
        {
            yield return segment;
        }

        yield return trailer;
    }

    private IEnumerable<X12Segment> BuildTrailerSegments(int transactionCount)
    {
        foreach (var trailer in InterchangeTrailerSegments)
        {
            if (trailer.Id.Equals("GE", StringComparison.OrdinalIgnoreCase))
            {
                var control = trailer.GetElement(1);
                yield return new X12Segment("GE", new[] { transactionCount.ToString(), control });
                continue;
            }

            yield return trailer;
        }
    }
}
