using System.Net;
using DotAndGame.Server;

namespace DotAndGame.Server;

public static class Program
{
    public static async Task Main()
    {
        ChatServer server = new(IPAddress.Any, 8888);
        await server.StartAsync();
    }
}