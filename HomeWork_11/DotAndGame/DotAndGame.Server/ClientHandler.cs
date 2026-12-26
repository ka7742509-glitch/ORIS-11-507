using System.Net.Sockets;

namespace DotAndGame.Server;

public sealed class ClientHandler
{
    private readonly TcpClient _client;
    private readonly StreamReader _reader;
    private readonly StreamWriter _writer;
    private readonly SemaphoreSlim _sendLock = new(1, 1);

    public string UserName { get; private set; } = "Неизвестный";

    public ClientHandler(TcpClient client)
    {
        _client = client;

        NetworkStream stream = client.GetStream();
        _reader = new StreamReader(stream);
        _writer = new StreamWriter(stream) { AutoFlush = true };
    }

    public async Task ReadNameAsync()
    {
        UserName = await _reader.ReadLineAsync() ?? "Неизвестный";
    }

    public async Task<string?> ReadMessageAsync()
    {
        return await _reader.ReadLineAsync();
    }

    public async Task SendAsync(string message)
    {
        await _sendLock.WaitAsync();

        try
        {
            await _writer.WriteLineAsync(message);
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