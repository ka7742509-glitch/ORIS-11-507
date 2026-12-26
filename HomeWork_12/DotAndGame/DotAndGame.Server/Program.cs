using System.Net;
using DotAndGame.Server;

namespace DotAndGame.Server;

public static class Program
{
    public static async Task Main()
    {
        var server = new TcpGameServer(IPAddress.Any, 8888);
        await server.StartAsync();
    }
}