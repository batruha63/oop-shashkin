using System.Net.Sockets;
namespace ChatServer;

class Program
{
    static void Main(string[] args)
    {
        int port = 5000;

        ChatServer server = new ChatServer(port);

        server.Log += message =>
        {
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {message}");
        };

        Console.CancelKeyPress += (sender, e) =>
        {
            e.Cancel = true;
            Console.WriteLine("\nОстановка сервера...");
            server.Stop();
            Environment.Exit(0);
        };

        Console.WriteLine("================================");
        Console.WriteLine("       CHAT SERVER");
        Console.WriteLine("================================");
        Console.WriteLine($"Порт: {port}");
        Console.WriteLine("Для остановки нажмите Ctrl+C.");
        Console.WriteLine();

        try
        {
            server.Start();
        }
        catch (SocketException ex)
        {
            Console.WriteLine($"Ошибка сервера: {ex.Message}");
        }
        catch (ObjectDisposedException)
        {
            Console.WriteLine("Сервер остановлен.");
        }
    }
}
