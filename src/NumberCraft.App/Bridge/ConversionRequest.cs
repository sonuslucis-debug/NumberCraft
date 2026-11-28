namespace NumberCraft.App.Bridge;

/// <summary>Message sent from the web UI to the C# conversion engine.</summary>
public sealed class ConversionRequest
{
    public long Id { get; set; }

    /// <summary>"convert" or "openUrl".</summary>
    public string? Op { get; set; }

    public int Radix { get; set; } = 10;

    public string? Text { get; set; }

    public int CustomRadix { get; set; } = 3;

    public bool Prefix { get; set; }

    public bool Group { get; set; }

    public bool Upper { get; set; } = true;

    public string? Url { get; set; }
}
