namespace Aurora.Samples.Parser.Preprocessors.Preprocessing;

internal sealed class WorkflowResult
{
    public required string CommandName { get; init; }

    public required int InputFileCount { get; init; }

    public required int TransactionCount { get; init; }

    public required int OutputFileCount { get; init; }

    public int CompliantCount { get; init; }

    public int NonCompliantCount { get; init; }

    public IReadOnlyList<string> Messages { get; init; } = Array.Empty<string>();
}
