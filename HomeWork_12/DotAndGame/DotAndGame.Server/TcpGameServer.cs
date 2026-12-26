using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using DotAndGame.Shared;

namespace DotAndGame.Server;

public sealed class TcpGameServer
{
    private readonly TcpListener _listener;
    private readonly GameState _state = new();
    private readonly List<ClientHandler> _clients = new();
    private readonly object _lock = new();

    public TcpGameServer(IPAddress address, int port)
    {
        _listener = new TcpListener(address, port);
    }

    public async Task StartAsync()
    {
        _listener.Start();
        Console.WriteLine("Сервер запущен. Ожидание подключений...");

        while (true)
        {
            TcpClient tcpClient = await _listener.AcceptTcpClientAsync();
            _ = Task.Run(() => HandleClientAsync(tcpClient));
        }
    }

    private async Task HandleClientAsync(TcpClient tcpClient)
    {
        var handler = new ClientHandler(tcpClient);
        bool registered = false;

        try
        {
            string? firstLine = await handler.ReadLineAsync();

            if (firstLine is null)
            {
                return;
            }

            GameMessage? join = JsonSerializer.Deserialize<GameMessage>(firstLine);

            if (join is null || join.Type != "Join" || string.IsNullOrWhiteSpace(join.Name))
            {
                return;
            }

            List<Player> players;
            List<GamePoint> points;

            lock (_lock)
            {
                Player? player = _state.AddPlayer(join.Name.Trim());

                if (player is null)
                {
                    players = new List<Player>();
                    points = new List<GamePoint>();
                }
                else
                {
                    handler.PlayerId = player.Id;
                    _clients.Add(handler);
                    registered = true;
                    players = _state.GetPlayers();
                    points = _state.GetPoints();
                }
            }

            if (!registered)
            {
                await handler.SendAsync(new GameMessage
                {
                    Type = "JoinRejected",
                    Reason = "Все цвета палитры заняты. Попробуйте подключиться позже."
                });
                return;
            }

            await handler.SendAsync(new GameMessage
            {
                Type = "GameState",
                Players = players,
                Points = points
            });

            await BroadcastAsync(new GameMessage { Type = "Players", Players = players });

            while (true)
            {
                string? line = await handler.ReadLineAsync();

                if (line is null)
                {
                    break;
                }

                GameMessage? message = JsonSerializer.Deserialize<GameMessage>(line);

                if (message is null || message.Type != "PlacePoint")
                {
                    continue;
                }

                GamePoint? point;

                lock (_lock)
                {
                    point = _state.AddPoint(handler.PlayerId, message.X, message.Y);
                }

                if (point is not null)
                {
                    await BroadcastAsync(new GameMessage
                    {
                        Type = "PointAdded",
                        PlayerId = point.PlayerId,
                        X = point.X,
                        Y = point.Y,
                        Color = point.Color
                    });
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
        }
        finally
        {
            List<Player> players;
            bool removed;

            lock (_lock)
            {
                _clients.Remove(handler);
                removed = registered && _state.RemovePlayer(handler.PlayerId);
                players = _state.GetPlayers();
            }

            handler.Close();

            if (removed)
            {
                await BroadcastAsync(new GameMessage { Type = "Players", Players = players });
            }
        }
    }

    private async Task BroadcastAsync(GameMessage message)
    {
        ClientHandler[] snapshot;

        lock (_lock)
        {
            snapshot = _clients.ToArray();
        }

        foreach (ClientHandler handler in snapshot)
        {
            try
            {
                await handler.SendAsync(message);
            }
            catch
            {
                lock (_lock)
                {
                    _clients.Remove(handler);
                }
            }
        }
    }
}