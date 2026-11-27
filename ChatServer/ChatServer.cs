using System.Net;
using System.Net.Sockets;
using System.Text;

namespace ChatServer;

public class ChatServer
{
    private const int HistoryLimit = 20;
    private readonly string _historyFilePath;
    private readonly TcpListener _listener;
    private readonly List<ClientHandler> _clients = new();
    private readonly List<ChatMessage> _history = new();
    private readonly object _lock = new();
    private readonly object _fileLock = new();

    public event Action<string>? Log;

    public void WriteLog(string message)
    {
        Log?.Invoke(message);
    }

    public ChatServer(int port, string historyFilePath = "chat_history.jsonl")
    {
        _listener = new TcpListener(IPAddress.Any, port);
        _historyFilePath = Path.GetFullPath(historyFilePath);
        LoadHistory();
    }

    private void LoadHistory()
    {
        lock (_fileLock)
        {
            if (!File.Exists(_historyFilePath))
                return;

            foreach (string line in File.ReadLines(_historyFilePath, Encoding.UTF8))
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                try
                {
                    ChatMessage msg = ChatMessage.FromJson(line);
                    if (msg.Type is "text" or "private")
                    {
                        _history.Add(msg);
                    }
                }
                catch (Exception ex)
                {
                    Log?.Invoke($"Пропущена повреждённая строка истории: {ex.Message}");
                }
            }
        }
    }

    public void SaveToHistory(ChatMessage message)
    {
        if (message.Type is not ("text" or "private"))
            return;

        lock (_lock)
        {
            _history.Add(message);
        }

        lock (_fileLock)
        {
            try
            {
                string? dir = Path.GetDirectoryName(_historyFilePath);
                if (!string.IsNullOrEmpty(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                File.AppendAllText(
                    _historyFilePath,
                    message.ToJson() + Environment.NewLine,
                    new UTF8Encoding(false));
            }
            catch (Exception ex)
            {
                Log?.Invoke($"Ошибка сохранения сообщения в историю: {ex.Message}");
            }
        }
    }

    
    public void SendHistoryToClient(ClientHandler client)
    {
        List<ChatMessage> messages;

        lock (_lock)
        {
            messages = _history
                .Where(m =>
                    m.Type == "text" ||
                    (m.Type == "private" &&
                    (m.Nick == client.Nick || m.Target == client.Nick)))
                .TakeLast(HistoryLimit)
                .ToList();
        }

        foreach (ChatMessage message in messages)
        {
            client.Send(message);
        }
    }


    public void Start()
    {
        _listener.Start();

        Log?.Invoke("Сервер запущен.");
        Log?.Invoke($"Файл истории: {_historyFilePath}");
        Log?.Invoke("Ожидание подключений...");

        while (true)
        {
            TcpClient client = _listener.AcceptTcpClient();

            ClientHandler handler = new ClientHandler(this, client);

            Thread thread = new Thread(handler.Run)
            {
                IsBackground = true
            };

            thread.Start();
        }
    }

    public bool AddClient(ClientHandler client)
    {
        lock (_lock)
        {
            if (_clients.Any(c =>
                c.Nick.Equals(client.Nick, StringComparison.OrdinalIgnoreCase)))
            {
                return false;
            }

            _clients.Add(client);
        }

        Log?.Invoke($"Пользователь {client.Nick} подключился.");

        Broadcast(new ChatMessage(
            "system",
            "SERVER",
            $"{client.Nick} вошёл в чат.",
            DateTime.Now
        ));

        SendUsersList();

        return true;
    }

    public void RemoveClient(ClientHandler client)
    {
        bool removed;

        lock (_lock)
        {
            removed = _clients.Remove(client);
        }

        if (!removed)
            return;

        Log?.Invoke($"Пользователь {client.Nick} отключился.");

        Broadcast(new ChatMessage(
            "system",
            "SERVER",
            $"{client.Nick} покинул чат.",
            DateTime.Now
        ));

        SendUsersList();
    }

    public void Broadcast(ChatMessage message)
    {
        List<ClientHandler> clients;

        lock (_lock)
        {
            clients = _clients.ToList();
        }

        foreach (ClientHandler client in clients)
        {
            client.Send(message);
        }
    }

    public void SendUsersList()
    {
        List<string> users;

        lock (_lock)
        {
            users = _clients.Select(c => c.Nick).ToList();
        }

        Broadcast(new ChatMessage(
            "users",
            "SERVER",
            "",
            DateTime.Now,
            users
        ));
    }

    public bool SendPrivateMessage(
        ClientHandler sender,
        string targetNick,
        ChatMessage message)
    {
        ClientHandler? recipient;

        lock (_lock)
        {
            recipient = _clients.FirstOrDefault(c =>
                c.Nick.Equals(
                    targetNick,
                    StringComparison.OrdinalIgnoreCase));
        }

        if (recipient == null)
        {
            return false;
        }

        SaveToHistory(message);

        sender.Send(message);

        if (!ReferenceEquals(sender, recipient))
        {
            recipient.Send(message);
        }

        Log?.Invoke(
            $"Личное сообщение: {sender.Nick} -> {recipient.Nick}");

        return true;
    }

    public void Stop()
    {
        _listener.Stop();
    }
}