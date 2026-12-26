using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text.Json;
using Codenames.Shared;

namespace Codenames.Server;

public sealed class TcpCodenamesServer
{
    private readonly TcpListener _listener;
    private readonly CodenamesGameState _state = new();
    private readonly List<ClientHandler> _clients = new();
    private readonly object _lock = new();

    public TcpCodenamesServer(IPAddress address, int port)
    {
        _listener = new TcpListener(address, port);
    }

    public async Task StartAsync()
    {
        _listener.Start();
        Console.WriteLine("Сервер запущен. Ожидание 4 игроков...");

        while (true)
        {
            TcpClient tcp;

            try
            {
                tcp = await _listener.AcceptTcpClientAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка приёма подключения: {ex.Message}");
                await Task.Delay(200);
                continue;
            }

            _ = Task.Run(() => HandleAsync(tcp));
        }
    }

    private static GameMessage? Parse(string line)
    {
        try
        {
            return JsonSerializer.Deserialize<GameMessage>(MessageProtector.Decrypt(line));
        }
        catch (CryptographicException)
        {
            return null;
        }
        catch (JsonException)
        {
            return null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private async Task HandleAsync(TcpClient tcp)
    {
        ClientHandler handler;

        try
        {
            handler = new ClientHandler(tcp);
        }
        catch
        {
            try { tcp.Close(); } catch { }
            return;
        }

        bool registered = false;

        try
        {
            string? first = await handler.ReadLineAsync();
            if (first is null) return;

            GameMessage? join = Parse(first);
            if (join is null || join.Type != "Join" || string.IsNullOrWhiteSpace(join.Name))
            {
                await SafeSendAsync(handler, new GameMessage { Type = "JoinRejected", Reason = "Некорректное сообщение регистрации." });
                return;
            }

            lock (_lock)
            { 
                Player? me = _state.AddPlayer(join.Name.Trim(), join.Gender?.Trim() ?? "Не указан");
                if (me is not null)
                {
                    handler.PlayerId = me.Id;
                    handler.IsSpymaster = me.Role == "Spymaster";
                    _clients.Add(handler);
                    registered = true;
                }
            }

            if (!registered)
            {
                string reason = _state.PlayerCount >= CodenamesGameState.MaxPlayers
                    ? "В игре уже 4 игрока."
                    : "Имя занято или данные некорректны.";

                await SafeSendAsync(handler, new GameMessage { Type = "JoinRejected", Reason = reason });
                return;
            }

            Console.WriteLine($"Подключился игрок {_state.GetPlayers().LastOrDefault()?.Name}");

            await SafeSendStateAsync(handler);
            await BroadcastPlayersAsync();

            bool started;
            lock (_lock) { started = _state.StartGame(); }

            if (started)
            {
                await BroadcastAsync(new GameMessage { Type = "GameStarted" });
                await BroadcastStateAsync();
                Console.WriteLine("Партия началась.");
            }

            while (true)
            {
                string? line = await handler.ReadLineAsync();
                if (line is null) break;

                GameMessage? msg = Parse(line);
                if (msg is null) continue;

                if (msg.Type == "Clue")
                {
                    bool ok;
                    lock (_lock) { ok = _state.SetClue(handler.PlayerId, msg.ClueWord ?? string.Empty, msg.ClueNumber); }

                    if (ok)
                    {
                        await BroadcastAsync(new GameMessage
                        {
                            Type = "Clue",
                            ClueWord = _state.ClueWord,
                            ClueNumber = _state.ClueNumber,
                            Team = _state.CurrentTeam
                        });
                        await BroadcastStatusAsync();
                    }
                }
                else if (msg.Type == "Guess")
                {
                    if (msg.CardIndex < 0 || msg.CardIndex >= 25) continue;

                    GuessResult r;
                    lock (_lock) { r = _state.Guess(handler.PlayerId, msg.CardIndex); }
                    if (!r.Accepted || r.Card is null) continue;

                    await BroadcastRevealAsync(r.Card);

                    if (r.GameOver)
                    {
                        await BroadcastAsync(new GameMessage
                        {
                            Type = "GameOver",
                            WinnerTeam = r.WinnerTeam,
                            Winners = _state.GetWinners(),
                            Reason = r.Reason
                        });
                        Console.WriteLine($"Партия завершена: {r.Reason}");
                    }
                    else
                    {
                        await BroadcastStatusAsync();
                    }
                }
                else if (msg.Type == "Pass")
                {
                    bool ok;
                    lock (_lock) { ok = _state.PassTurn(handler.PlayerId); }
                    if (ok) await BroadcastStatusAsync();
                }
                else if (msg.Type == "Restart")
                {
                    bool restarted;
                    lock (_lock) { restarted = _state.Restart(); }

                    if (restarted)
                    {
                        await BroadcastAsync(new GameMessage { Type = "Status", Phase = "Waiting", CurrentTeam = "Red" });
                        await BroadcastStateAsync();

                        bool again;
                        lock (_lock) { again = _state.StartGame(); }

                        if (again)
                        {
                            await BroadcastAsync(new GameMessage { Type = "GameStarted" });
                            await BroadcastStateAsync();
                            Console.WriteLine("Новая партия началась.");
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Соединение завершено: {ex.Message}");
        }
        finally
        {
            bool removed;
            bool roundReset = false;

            lock (_lock)
            {
                _clients.Remove(handler);
                removed = registered && _state.RemovePlayer(handler.PlayerId, out roundReset);
            }

            handler.Close();

            if (removed)
            {
                if (roundReset)
                {
                    ClientHandler[] snap;

                    lock (_lock)
                    {
                        snap = _clients.ToArray();
                        _clients.Clear();
                    }

                    foreach (var h in snap)
                    {
                        await SafeSendAsync(h, new GameMessage
                        {
                            Type = "Status",
                            Phase = "Waiting",
                            CurrentTeam = "Red",
                            Reason = "Игрок покинул партию — сессия сброшена. Переподключитесь."
                        });

                        h.Close();
                    }

                    Console.WriteLine("Игрок вышел посреди партии — сессия сброшена.");
                }
                else
                {
                    await BroadcastPlayersAsync();
                }
            }
        }
    }

    private static async Task SafeSendAsync(ClientHandler h, GameMessage m)
    {
        try { await h.SendAsync(m); } catch { }
    }

    private GameMessage BuildState(ClientHandler h)
    {
        lock (_lock)
        {
            return new GameMessage
            {
                Type = "GameState",
                PlayerId = h.PlayerId,
                Players = _state.GetPlayers(),
                Cards = _state.GetCards(h.IsSpymaster),
                Phase = _state.Phase,
                CurrentTeam = _state.CurrentTeam,
                ClueWord = _state.ClueWord,
                ClueNumber = _state.ClueNumber,
                RedLeft = _state.TeamLeft("Red"),
                BlueLeft = _state.TeamLeft("Blue")
            };
        }
    }

    private async Task SafeSendStateAsync(ClientHandler h)
    {
        try { await h.SendAsync(BuildState(h)); } catch { }
    }

    private async Task BroadcastStateAsync()
    {
        ClientHandler[] snap;
        lock (_lock) snap = _clients.ToArray();
        foreach (var h in snap) { await SafeSendStateAsync(h); }
    }

    private async Task BroadcastPlayersAsync()
    {
        List<Player> players;
        lock (_lock) players = _state.GetPlayers();
        await BroadcastAsync(new GameMessage { Type = "Players", Players = players });
    }

    private async Task BroadcastStatusAsync()
    {
        GameMessage m;

        lock (_lock)
        {
            m = new GameMessage
            {
                Type = "Status",
                Phase = _state.Phase,
                CurrentTeam = _state.CurrentTeam,
                ClueWord = _state.ClueWord,
                ClueNumber = _state.ClueNumber,
                RedLeft = _state.TeamLeft("Red"),
                BlueLeft = _state.TeamLeft("Blue")
            };
        }

        await BroadcastAsync(m);
    }

    private async Task BroadcastRevealAsync(Card card)
    {
        ClientHandler[] snap;
        lock (_lock) snap = _clients.ToArray();

        foreach (var h in snap)
        {
            var c = new Card
            {
                Index = card.Index,
                Word = card.Word,
                Revealed = card.Revealed,
                Secret = h.IsSpymaster ? card.Secret : string.Empty
            };

            await SafeSendAsync(h, new GameMessage { Type = "CardRevealed", Cards = new List<Card> { c } });
        }
    }

    private async Task BroadcastAsync(GameMessage m)
    {
        ClientHandler[] snap;
        lock (_lock) snap = _clients.ToArray();

        bool lost = false;

        foreach (var h in snap)
        {
            try
            {
                await h.SendAsync(m);
            }
            catch
            {
                lock (_lock) _clients.Remove(h);
                h.Close();
                lost = true;
            }
        }

        if (lost && m.Type != "Players")
        {
            await BroadcastPlayersAsync();
        }
    }
}