using System.Net.Sockets;
using System.Text;

namespace ChatServer;

public class ClientHandler
{
    private readonly ChatServer _server;
    private readonly TcpClient _client;
    private StreamReader? _reader;
    private StreamWriter? _writer;
    private readonly object _sendLock = new();

    public string Nick { get; private set; } = "";

    public ClientHandler(ChatServer server, TcpClient client)
    {
        _server = server;
        _client = client;
    }

    public void Run()
    {
        bool registered = false;

        try
        {
            NetworkStream stream = _client.GetStream();

            _reader = new StreamReader(stream, Encoding.UTF8);
            _writer = new StreamWriter(stream, new UTF8Encoding(false))
            {
                AutoFlush = true
            };

            string? firstMessage = _reader.ReadLine();

            if (firstMessage == null)
                return;

            ChatMessage joinMessage = ChatMessage.FromJson(firstMessage);

            if (joinMessage.Type != "join" ||
                string.IsNullOrWhiteSpace(joinMessage.Nick))
            {
                Send(new ChatMessage(
                    "error", "SERVER",
                    "Некорректный запрос на подключение.",
                    DateTime.Now
                ));

                return;
            }

            Nick = joinMessage.Nick.Trim();

            if (Nick.Length > 20)
            {
                Send(new ChatMessage(
                    "error", "SERVER",
                    "Ник не должен превышать 20 символов.",
                    DateTime.Now
                ));

                return;
            }

            if (!_server.AddClient(this))
            {
                Send(new ChatMessage(
                    "error", "SERVER",
                    "Этот ник уже занят.",
                    DateTime.Now
                ));

                return;
            }

            registered = true;

            Send(new ChatMessage(
                "joined", "SERVER",
                "Вы успешно подключились к чату.",
                DateTime.Now
            ));

            _server.SendHistoryToClient(this);

            string? line;

            while ((line = _reader.ReadLine()) != null)
            {
                ChatMessage message = ChatMessage.FromJson(line);

                if (message.Type == "text" &&
                    !string.IsNullOrWhiteSpace(message.Text))
                {
                    string text = message.Text.Trim();

                    if (text.Length > 2000)
                        continue;

                    ChatMessage chatMessage = new ChatMessage(
                        "text",
                        Nick,
                        text,
                        DateTime.Now
                    );

                    _server.WriteLog(
                        $"[{DateTime.Now:HH:mm:ss}] {Nick}: {text}"
                    );

                    _server.SaveToHistory(chatMessage);
                    _server.Broadcast(chatMessage);
                }
                else if (message.Type == "private" &&
                         !string.IsNullOrWhiteSpace(message.Target) &&
                         !string.IsNullOrWhiteSpace(message.Text))
                {
                    string text = message.Text.Trim();
                    string target = message.Target.Trim();

                    if (text.Length > 2000)
                        continue;

                    ChatMessage privateMessage = new ChatMessage(
                        "private",
                        Nick,
                        text,
                        DateTime.Now,
                        null,
                        target
                    );

                    bool sent = _server.SendPrivateMessage(
                        this,
                        target,
                        privateMessage
                    );

                    if (!sent)
                    {
                        Send(new ChatMessage(
                            "error",
                            "SERVER",
                            "Пользователь больше не в сети.",
                            DateTime.Now
                        ));
                    }
                }
            }
        }
        catch (IOException)
        {
        }
        catch (SocketException)
        {
        }
        catch (Exception ex)
        {
            _server.WriteLog(
                $"Ошибка клиента {Nick}: {ex.Message}"
            );
        }
        finally
        {
            if (registered)
                _server.RemoveClient(this);

            _reader?.Dispose();
            _writer?.Dispose();
            _client.Close();
        }
    }

    public void Send(ChatMessage message)
    {
        try
        {
            lock (_sendLock)
            {
                _writer?.WriteLine(message.ToJson());
            }
        }
        catch (IOException)
        {
            _client.Close();
        }
        catch (ObjectDisposedException)
        {
            _client.Close();
        }
    }
}