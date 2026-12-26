using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Codenames.Shared;

namespace Codenames.Server;

public sealed class ClientHandler
{
    private const int MaxLineLength = 64 * 1024;

    private readonly TcpClient _client;
    private readonly StreamReader _reader;
    private readonly StreamWriter _writer;
    private readonly SemaphoreSlim _sendLock = new(1, 1);
    private int _closed;

    public string PlayerId { get; set; } = string.Empty;
    public bool IsSpymaster { get; set; }

    public ClientHandler(TcpClient client)
    {
        _client = client;
        NetworkStream stream = client.GetStream();
        _reader = new StreamReader(stream);
        _writer = new StreamWriter(stream) { AutoFlush = true };
    }

    public async Task<string?> ReadLineAsync()
    {
        var builder = new StringBuilder();
        char[] buffer = new char[1];

        while (true)
        {
            int read = await _reader.ReadAsync(buffer, 0, 1);

            if (read == 0)
            {
                return builder.Length == 0 ? null : builder.ToString();
            }

            char c = buffer[0];

            if (c == '\n')
            {
                return builder.ToString();
            }

            if (c == '\r')
            {
                continue;
            }

            builder.Append(c);

            if (builder.Length > MaxLineLength)
            {
                throw new InvalidDataException("Сообщение превышает допустимый размер.");
            }
        }
    }

    public async Task SendAsync(GameMessage message)
    {
        string payload = MessageProtector.Encrypt(JsonSerializer.Serialize(message));

        await _sendLock.WaitAsync();
        try
        {
            await _writer.WriteLineAsync(payload);
        }
        finally
        {
            _sendLock.Release();
        }
    }

    public void Close()
    {
        if (Interlocked.Exchange(ref _closed, 1) == 1)
        {
            return;
        }

        try { _client.Close(); } catch { }
    }
}