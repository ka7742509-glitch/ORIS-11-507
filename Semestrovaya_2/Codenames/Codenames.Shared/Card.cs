namespace Codenames.Shared;

public class Card
{
    public int Index { get; set; }
    public string Word { get; set; } = string.Empty;
    public string Secret { get; set; } = string.Empty;
    public string? Revealed { get; set; }
}