using System.Net;
using System.Net.Sockets;

namespace DotAndGame.Server;

public sealed class ChatServer
{
    private readonly TcpListener _listener;
    private readonly List<ClientHandler> _clients = new();
    private readonly object _lock = new();

    public ChatServer(IPAddress address, int port)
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
        ClientHandler handler = new(tcpClient);

        try
        {
            await handler.ReadNameAsync();

            lock (_lock)
            {
                _clients.Add(handler);
            }

            Console.WriteLine($"{handler.UserName} вошёл в чат");
            await BroadcastAsync($"{handler.UserName} вошёл в чат");

            while (true)
            {
                string? message = await handler.ReadMessageAsync();

                if (message is null)
                {
                    break;
                }

                Console.WriteLine($"{handler.UserName}: {message}");
                await BroadcastAsync($"{handler.UserName}: {message}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
        }
        finally
        {
            lock (_lock)
            {
                _clients.Remove(handler);
            }

            handler.Close();
            Console.WriteLine($"{handler.UserName} вышел из чата");
            await BroadcastAsync($"{handler.UserName} вышел из чата");
        }
    }

    private async Task BroadcastAsync(string message)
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