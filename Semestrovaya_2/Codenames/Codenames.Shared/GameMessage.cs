namespace Codenames.Shared;

public class GameMessage
{
    public string Type { get; set; } = string.Empty;
    public string? Name { get; set; }
    public string? Gender { get; set; }
    public string? PlayerId { get; set; }
    public string? Team { get; set; }
    public string? ClueWord { get; set; }
    public int ClueNumber { get; set; }
    public int CardIndex { get; set; }
    public string? Reason { get; set; }
    public string? WinnerTeam { get; set; }
    public List<string>? Winners { get; set; }
    public List<Player>? Players { get; set; }
    public List<Card>? Cards { get; set; }
    public int RedLeft { get; set; }
    public int BlueLeft { get; set; }
    public string? CurrentTeam { get; set; }
    public string? Phase { get; set; }
}