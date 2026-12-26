using System.Net.Sockets;

const string Host = "127.0.0.1";
const int Port = 8888;

try
{
    TcpClient client = new();
    await client.ConnectAsync(Host, Port);

    Console.Write("Введите ваше имя: ");
    string userName = Console.ReadLine() ?? "Неизвестный";

    NetworkStream stream = client.GetStream();
    StreamReader reader = new(stream);
    StreamWriter writer = new(stream) { AutoFlush = true };

    await writer.WriteLineAsync(userName);

    _ = Task.Run(async () =>
    {
        try
        {
            while (true)
            {
                string? message = await reader.ReadLineAsync();

                if (message is null)
                {
                    break;
                }

                Console.WriteLine(message);
            }
        }
        catch
        {
            Console.WriteLine("Соединение прервано.");
        }
    });

    while (true)
    {
        string? message = Console.ReadLine();

        if (string.IsNullOrWhiteSpace(message))
        {
            break;
        }

        await writer.WriteLineAsync(message);
    }

    client.Close();
}
catch (Exception ex)
{
    Console.WriteLine(ex.Message);
}