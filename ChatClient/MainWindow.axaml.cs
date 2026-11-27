
using System.Collections.Concurrent;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.Media;
using ChatClient.Models;
using ChatClient.Services;

namespace ChatClient;

public partial class MainWindow : Window
{
    private readonly ChatClientService _chatService = new();
    private bool _chatOpened = false;

    private ChatWindow? _chatWindow;

    private readonly ConcurrentQueue<ChatMessage> _messagesBeforeChat = new();

    public MainWindow()
    {
        InitializeComponent();

        ConnectButton.Click += ConnectButton_Click;

        _chatService.MessageReceived += OnMessageReceived;
        _chatService.ConnectionError += OnConnectionError;
        _chatService.Disconnected += OnDisconnected;
    }

    private async void ConnectButton_Click(
        object? sender,
        RoutedEventArgs e)
    {
        string nick = NickBox.Text?.Trim() ?? "";
        string ip = IpBox.Text?.Trim() ?? "";
        string portText = PortBox.Text?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(nick))
        {
            StatusText.Text = "Введите никнейм.";
            return;
        }

        if (nick.Length > 20)
        {
            StatusText.Text = "Ник не должен превышать 20 символов.";
            return;
        }

        if (!int.TryParse(portText, out int port) ||
            port < 1 || port > 65535)
        {
            StatusText.Text = "Введите корректный порт.";
            return;
        }

        if (string.IsNullOrWhiteSpace(ip))
        {
            StatusText.Text = "Введите IP-адрес сервера.";
            return;
        }

        ConnectButton.IsEnabled = false;
        StatusText.Text = "Подключение...";
        StatusText.Foreground = Brushes.Gray;

        try
        {
            await _chatService.ConnectAsync(ip, port, nick);
        }
        catch
        {
            ConnectButton.IsEnabled = true;
        }
    }

    private void OnMessageReceived(ChatMessage message)
    {
        // Если окно чата уже создано, передаём сообщения ему.
        if (_chatWindow != null)
        {
            _chatWindow.HandleIncomingMessage(message);
            return;
        }

        // До открытия чата сохраняем сообщения, кроме служебных.
        if (message.Type != "joined" && message.Type != "error")
        {
            _messagesBeforeChat.Enqueue(message);
            return;
        }

        Dispatcher.UIThread.Post(() =>
        {
            if (message.Type == "joined" && !_chatOpened)
            {
                _chatOpened = true;

                _chatWindow = new ChatWindow(
                    _chatService,
                    NickBox.Text?.Trim() ?? "");

                _chatWindow.Closed += (_, _) => Close();

                _chatWindow.Show();

                // Передаём окну чата сообщения, пришедшие раньше.
                while (_messagesBeforeChat.TryDequeue(out ChatMessage? pending))
                {
                    _chatWindow.HandleIncomingMessage(pending);
                }

                _chatService.MessageReceived -= OnMessageReceived;

                Hide();
            }
            else if (message.Type == "error")
            {
                StatusText.Text = message.Text;
                StatusText.Foreground = Brushes.Red;

                ConnectButton.IsEnabled = true;
                _chatService.Close();
            }
        });
    }

    private void OnConnectionError(string error)
    {
        Dispatcher.UIThread.Post(() =>
        {
            StatusText.Text = error;
            StatusText.Foreground = Brushes.Red;
            ConnectButton.IsEnabled = true;
        });
    }

    private void OnDisconnected()
    {
        Dispatcher.UIThread.Post(() =>
        {
            if (!_chatOpened)
            {
                StatusText.Text = "Соединение закрыто.";
                ConnectButton.IsEnabled = true;
            }
        });
    }
}
