using Codenames.Shared;

namespace Codenames.Server;

public sealed class GuessResult
{
    public Card? Card { get; set; }
    public bool SwitchTurn { get; set; }
    public bool GameOver { get; set; }
    public string? WinnerTeam { get; set; }
    public string Reason { get; set; } = string.Empty;
    public bool Accepted { get; set; }
}

public sealed class CodenamesGameState
{
    public const int MaxPlayers = 4;
    private const int MaxNameLength = 30;
    private const int MaxEmailLength = 100;
    private const int MaxClueLength = 30;
    private const int BoardSize = 25;

    private static readonly string[] TeamOrder = { "Red", "Red", "Blue", "Blue" };
    private static readonly string[] RoleOrder = { "Spymaster", "Operative", "Spymaster", "Operative" };
    private static readonly string[] ColorOrder = { "#E74C3C", "#C0392B", "#3498DB", "#2980B9" };

    private readonly List<Player> _players = new();
    private readonly List<Card> _cards = new();
    private readonly object _lock = new();

    private string _phase = "Waiting";
    private string _currentTeam = "Red";
    private string _clueWord = string.Empty;
    private int _clueNumber;
    private int _guessesLeft;
    private string? _winnerTeam;
    private string _reason = string.Empty;

    public string Phase { get { lock (_lock) return _phase; } }
    public string CurrentTeam { get { lock (_lock) return _currentTeam; } }
    public string ClueWord { get { lock (_lock) return _clueWord; } }
    public int ClueNumber { get { lock (_lock) return _clueNumber; } }
    public string? WinnerTeam { get { lock (_lock) return _winnerTeam; } }
    public string Reason { get { lock (_lock) return _reason; } }
    public int PlayerCount { get { lock (_lock) return _players.Count; } }

    public Player? AddPlayer(string name, string gender)
    {
        lock (_lock)
        {
            if (_players.Count >= MaxPlayers) return null;

            int i = _players.Count;
            var p = new Player
            {
                Id = Guid.NewGuid().ToString(),
                Name = name,
                Gender = string.IsNullOrWhiteSpace(gender) ? "Не указан" : gender.Trim(),
                Team = TeamOrder[i],
                Role = RoleOrder[i],
                Color = ColorOrder[i]
            };
            _players.Add(p);
            return Copy(p);
        }
    }

    public bool RemovePlayer(string id, out bool roundReset)
    {
        lock (_lock)
        {
            roundReset = false;
            var p = _players.FirstOrDefault(x => x.Id == id);
            if (p is null) return false;

            bool wasPlaying = _phase != "Waiting";
            _players.Remove(p);

            if (_players.Count == 0)
            {
                Reset();
            }
            else if (wasPlaying)
            {
                Reset();
                ReassignRoles();
                roundReset = true;
            }

            return true;
        }
    }

    public List<Player> GetPlayers()
    {
        lock (_lock) return _players.Select(Copy).ToList();
    }

    public bool StartGame()
    {
        lock (_lock)
        {
            if (_players.Count != MaxPlayers || _phase != "Waiting") return false;
            BuildBoard();
            _phase = "Clue";
            _currentTeam = "Red";
            return true;
        }
    }

    public bool Restart()
    {
        lock (_lock)
        {
            if (_phase != "Over") return false;
            Reset();
            return true;
        }
    }

    public List<Card> GetCards(bool includeSecret)
    {
        lock (_lock)
        {
            return _cards.Select(c => new Card
            {
                Index = c.Index,
                Word = c.Word,
                Revealed = c.Revealed,
                Secret = includeSecret ? c.Secret : string.Empty
            }).ToList();
        }
    }

    public bool SetClue(string playerId, string word, int number)
    {
        lock (_lock)
        {
            if (_phase != "Clue") return false;

            var p = _players.FirstOrDefault(x => x.Id == playerId);
            if (p is null || p.Role != "Spymaster" || p.Team != _currentTeam) return false;

            string trimmed = word?.Trim() ?? string.Empty;
            if (trimmed.Length == 0 || trimmed.Length > MaxClueLength) return false;
            if (trimmed.Any(char.IsWhiteSpace)) return false;
            if (number < 1 || number > 9) return false;

            _clueWord = trimmed;
            _clueNumber = number;
            _guessesLeft = number + 1;
            _phase = "Guess";
            return true;
        }
    }
    
    public bool PassTurn(string playerId)
    {
        lock (_lock)
        {
            if (_phase != "Guess") return false;
            var p = _players.FirstOrDefault(x => x.Id == playerId);
            if (p is null || p.Role != "Operative" || p.Team != _currentTeam) return false;
            Switch();
            return true;
        }
    }

    public GuessResult Guess(string playerId, int index)
    {
        lock (_lock)
        {
            var res = new GuessResult();
            if (_phase != "Guess") return res;
            if (index < 0 || index >= _cards.Count) return res;

            var p = _players.FirstOrDefault(x => x.Id == playerId);
            if (p is null || p.Role != "Operative" || p.Team != _currentTeam) return res;

            var card = _cards.FirstOrDefault(c => c.Index == index);
            if (card is null || card.Revealed is not null) return res;

            card.Revealed = card.Secret;
            res.Card = Copy(card);
            res.Accepted = true;

            if (card.Secret == "Assassin")
            {
                _phase = "Over";
                _winnerTeam = Other(_currentTeam);
                _reason = $"{p.Name} открыл убийцу";
                res.GameOver = true;
                res.WinnerTeam = _winnerTeam;
                res.Reason = _reason;
                return res;
            }

            if (card.Secret == _currentTeam)
            {
                if (TeamLeft(_currentTeam) == 0)
                {
                    _phase = "Over";
                    _winnerTeam = _currentTeam;
                    _reason = "Все слова команды найдены";
                    res.GameOver = true;
                    res.WinnerTeam = _winnerTeam;
                    res.Reason = _reason;
                    return res;
                }

                _guessesLeft--;
                if (_guessesLeft <= 0) { Switch(); res.SwitchTurn = true; }
                return res;
            }

            if (card.Secret == Other(_currentTeam) && TeamLeft(card.Secret) == 0)
            {
                _phase = "Over";
                _winnerTeam = card.Secret;
                _reason = "Соперник нашёл все свои слова";
                res.GameOver = true;
                res.WinnerTeam = _winnerTeam;
                res.Reason = _reason;
                return res;
            }

            Switch();
            res.SwitchTurn = true;
            return res;
        }
    }

    public int TeamLeft(string team)
    {
        lock (_lock) return _cards.Count(c => c.Secret == team && c.Revealed is null);
    }

    public List<string> GetWinners()
    {
        lock (_lock)
        {
            if (_winnerTeam is null) return new List<string>();
            return _players.Where(p => p.Team == _winnerTeam).Select(p => p.Name).ToList();
        }
    }

    private void Switch()
    {
        _currentTeam = Other(_currentTeam);
        _phase = "Clue";
        _clueWord = string.Empty;
        _clueNumber = 0;
        _guessesLeft = 0;
    }

    private static string Other(string t) => t == "Red" ? "Blue" : "Red";

    private void Reset()
    {
        _cards.Clear();
        _phase = "Waiting";
        _currentTeam = "Red";
        _clueWord = string.Empty;
        _clueNumber = 0;
        _guessesLeft = 0;
        _winnerTeam = null;
        _reason = string.Empty;
    }

    private void ReassignRoles()
    {
        for (int i = 0; i < _players.Count && i < TeamOrder.Length; i++)
        {
            _players[i].Team = TeamOrder[i];
            _players[i].Role = RoleOrder[i];
            _players[i].Color = ColorOrder[i];
        }
    }

    private void BuildBoard()
    {
        _cards.Clear();

        var words = WordPool.Words.Distinct().OrderBy(_ => Random.Shared.Next()).Take(BoardSize).ToList();
        while (words.Count < BoardSize)
        {
            words.Add($"слово {words.Count + 1}");
        }

        var secrets = new List<string>();
        for (int i = 0; i < 9; i++) secrets.Add("Red");
        for (int i = 0; i < 8; i++) secrets.Add("Blue");
        for (int i = 0; i < 7; i++) secrets.Add("Neutral");
        secrets.Add("Assassin");
        secrets = secrets.OrderBy(_ => Random.Shared.Next()).ToList();

        for (int i = 0; i < BoardSize; i++)
        {
            _cards.Add(new Card { Index = i, Word = words[i], Secret = secrets[i] });
        }
    }
    
    private static Player Copy(Player p) => new() { Id = p.Id, Name = p.Name, Gender = p.Gender, Team = p.Team, Role = p.Role, Color = p.Color };
    private static Card Copy(Card c) => new() { Index = c.Index, Word = c.Word, Secret = c.Secret, Revealed = c.Revealed };
}