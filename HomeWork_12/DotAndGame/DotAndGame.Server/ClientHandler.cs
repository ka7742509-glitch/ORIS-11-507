using System.Net.Sockets;
using System.Text.Json;
using DotAndGame.Shared;

namespace DotAndGame.Server;

public sealed class ClientHandler
{
    private readonly TcpClient _client;
    private readonly StreamReader _reader;
    private readonly StreamWriter _writer;
    private readonly SemaphoreSlim _sendLock = new(1, 1);

    public string PlayerId { get; set; } = string.Empty;

    public ClientHandler(TcpClient client)
    {
        _client = client;

        NetworkStream stream = client.GetStream();
        _reader = new StreamReader(stream);
        _writer = new StreamWriter(stream) { AutoFlush = true };
    }

    public async Task<string?> ReadLineAsync()
    {
        return await _reader.ReadLineAsync();
    }

    public async Task SendAsync(GameMessage message)
    {
        string json = JsonSerializer.Serialize(message);

        await _sendLock.WaitAsync();

        try
        {
            await _writer.WriteLineAsync(json);
        }
        finally
        {
            _sendLock.Release();
        }
    }

    public void Close()
    {
        _client.Close();
    }
}