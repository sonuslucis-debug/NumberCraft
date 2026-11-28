using NumberCraft.Core;

namespace NumberCraft.App.Bridge;

/// <summary>Message returned to the web UI.</summary>
public sealed class ConversionResponse
{
    public long Id { get; set; }

    public bool Ok { get; set; }

    public bool Empty { get; set; }

    public string? Error { get; set; }

    public int ErrorPosition { get; set; }

    public Dictionary<string, string>? Values { get; set; }

    public NumberAnalysis? Analysis { get; set; }

    public static ConversionResponse Failure(long id, string error) => new()
    {
        Id = id,
        Ok = false,
        Error = error
    };
}
