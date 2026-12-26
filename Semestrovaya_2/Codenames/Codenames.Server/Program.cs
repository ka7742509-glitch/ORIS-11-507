using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Codenames.Server;

public static class Program
{
    public static async Task Main()
    {
        try { Console.OutputEncoding = Encoding.UTF8; } catch { }

        Console.WriteLine("CODENAMES SERVER");

        try
        {
            var server = new TcpCodenamesServer(IPAddress.Any, 8888);
            await server.StartAsync();
        }
        catch (SocketException ex) when (ex.SocketErrorCode == SocketError.AddressAlreadyInUse)
        {
            Console.WriteLine("Порт 8888 уже занят. Закройте предыдущий сервер и запустите снова.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Сервер остановлен: {ex.Message}");
        }

        Console.WriteLine("Нажмите Enter, чтобы закрыть окно.");
        Console.ReadLine();
    }
}