using System.Net.Sockets;
using System.Text.Json;
using DotAndGame.Shared;

namespace DotAndGame.Services;

public sealed class TcpGameClient : IDisposable
{
    private TcpClient? _client;
    private StreamReader? _reader;
    private StreamWriter? _writer;

    public event Action<GameMessage>? MessageReceived;
    public event Action? Disconnected;

    public async Task ConnectAsync(string host, int port, string userName)
    {
        if (_client is not null)
        {
            throw new InvalidOperationException("Клиент уже подключён.");
        }

        var client = new TcpClient();

        try
        {
            await client.ConnectAsync(host, port);

            NetworkStream stream = client.GetStream();
            var reader = new StreamReader(stream);
            var writer = new StreamWriter(stream) { AutoFlush = true };

            _client = client;
            _reader = reader;
            _writer = writer;

            await SendAsync(new GameMessage { Type = "Join", Name = userName });

            _ = ReceiveMessagesAsync();
        }
        catch
        {
            client.Dispose();
            throw;
        }
    }

    public async Task SendPointAsync(float x, float y)
    {
        await SendAsync(new GameMessage { Type = "PlacePoint", X = x, Y = y });
    }

    private async Task SendAsync(GameMessage message)
    {
        if (_writer is null)
        {
            throw new InvalidOperationException("Нет подключения к серверу.");
        }

        string json = JsonSerializer.Serialize(message);
        await _writer.WriteLineAsync(json);
    }

    private async Task ReceiveMessagesAsync()
    {
        try
        {
            while (_reader is not null)
            {
                string? line = await _reader.ReadLineAsync();

                if (line is null)
                {
                    break;
                }

                GameMessage? message = JsonSerializer.Deserialize<GameMessage>(line);

                if (message is not null)
                {
                    MessageReceived?.Invoke(message);
                }
            }

            Disconnected?.Invoke();
        }
        catch (IOException)
        {
            Disconnected?.Invoke();
        }
        catch (ObjectDisposedException)
        {
        }
    }

    public void Dispose()
    {
        _reader?.Dispose();
        _writer?.Dispose();
        _client?.Dispose();
        _reader = null;
        _writer = null;
        _client = null;
    }
}