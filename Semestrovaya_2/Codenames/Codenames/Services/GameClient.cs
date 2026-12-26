using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text.Json;
using Codenames.Shared;

namespace Codenames.Services;

public sealed class GameClient : IDisposable
{
    private TcpClient? _client;
    private StreamReader? _reader;
    private StreamWriter? _writer;
    private readonly SemaphoreSlim _sendLock = new(1, 1);
    private int _disposed;

    public string PlayerId { get; private set; } = string.Empty;

    public event Action<GameMessage>? MessageReceived;
    public event Action? Disconnected;
    
    public async Task ConnectAsync(string host, int port, string name, string gender)
    {
        if (_client is not null)
        {
            throw new InvalidOperationException("Подключение уже установлено.");
        }

        var client = new TcpClient();

        try
        {
            await client.ConnectAsync(host, port);

            NetworkStream stream = client.GetStream();
            _client = client;
            _reader = new StreamReader(stream);
            _writer = new StreamWriter(stream) { AutoFlush = true };

            await SendAsync(new GameMessage { Type = "Join", Name = name, Gender = gender });

            _ = ReceiveLoopAsync();
        }
        catch
        {
            client.Dispose();
            _client = null;
            _reader = null;
            _writer = null;
            throw;
        }
    }

    private void Cleanup(TcpClient client)
    {
        try { client.Dispose(); } catch { }
        _client = null;
        _reader = null;
        _writer = null;
    }

    public async Task SendAsync(GameMessage message)
    {
        StreamWriter? writer = _writer;

        if (writer is null || Volatile.Read(ref _disposed) == 1)
        {
            throw new InvalidOperationException("Нет подключения к серверу.");
        }

        string payload = MessageProtector.Encrypt(JsonSerializer.Serialize(message));

        await _sendLock.WaitAsync();
        try
        {
            await writer.WriteLineAsync(payload);
        }
        finally
        {
            _sendLock.Release();
        }
    }

    private async Task ReceiveLoopAsync()
    {
        StreamReader? reader = _reader;

        try
        {
            while (reader is not null && Volatile.Read(ref _disposed) == 0)
            {
                string? line = await reader.ReadLineAsync();

                if (line is null)
                {
                    break;
                }

                GameMessage? message;

                try
                {
                    message = JsonSerializer.Deserialize<GameMessage>(MessageProtector.Decrypt(line));
                }
                catch (CryptographicException)
                {
                    continue;
                }
                catch (JsonException)
                {
                    continue;
                }
                catch (Exception)
                {
                    continue;
                }

                if (message is null)
                {
                    continue;
                }

                if (message.Type == "GameState" && !string.IsNullOrEmpty(message.PlayerId))
                {
                    PlayerId = message.PlayerId;
                }

                try
                {
                    MessageReceived?.Invoke(message);
                }
                catch
                {
                }
            }
        }
        catch
        {
        }
        finally
        {
            try { Disconnected?.Invoke(); } catch { }
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 1)
        {
            return;
        }

        try { _reader?.Dispose(); } catch { }
        try { _writer?.Dispose(); } catch { }
        try { _client?.Dispose(); } catch { }

        _reader = null;
        _writer = null;
        _client = null;
    }
}