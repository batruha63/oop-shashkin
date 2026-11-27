
using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using ChatClient.Models;
using ChatClient.Services;

namespace ChatClient;

public class ChatDisplayItem
{
    public string Text { get; init; } = "";
    public bool IsPrivate { get; init; }

    public IBrush CardBackground => IsPrivate
        ? new SolidColorBrush(Color.Parse("#FFF3CD"))
        : Brushes.Transparent;

    public IBrush CardBorderBrush => IsPrivate
        ? new SolidColorBrush(Color.Parse("#E0A800"))
        : Brushes.Transparent;

    public Thickness CardBorderThickness => IsPrivate
        ? new Thickness(1.5)
        : new Thickness(0);

    public FontWeight TextFontWeight => IsPrivate
        ? FontWeight.SemiBold
        : FontWeight.Normal;

    public IBrush TextForeground => IsPrivate
        ? new SolidColorBrush(Color.Parse("#3B2F00"))
        : Brushes.Black;
}

public partial class ChatWindow : Window
{
    private readonly ChatClientService _chatService;
    private readonly ObservableCollection<ChatDisplayItem> _messages = new();
    private readonly ObservableCollection<string> _users = new();
    private readonly string _nick;

    public ChatWindow(ChatClientService chatService, string nick)
    {
        InitializeComponent();

        _chatService = chatService;
        _nick = nick;

        MessagesList.ItemsSource = _messages;
        UsersList.ItemsSource = _users;

        Title = "Групповой чат — " + nick;

        SendButton.Click += SendButton_Click;
        PrivateButton.Click += PrivateButton_Click;
        MessageInput.KeyDown += MessageInput_KeyDown;
        UsersList.SelectionChanged += UsersList_SelectionChanged;

        _chatService.MessageReceived += OnMessageReceived;
        _chatService.ConnectionError += OnConnectionError;

        AddMessage("Вы подключились к чату.");
    }

    // Позволяет MainWindow передавать сообщения в открытое окно чата.
    public void HandleIncomingMessage(ChatMessage message)
    {
        OnMessageReceived(message);
    }

    private void UsersList_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (UsersList.SelectedItem is string selectedUser)
        {
            if (selectedUser.Equals(_nick, StringComparison.OrdinalIgnoreCase))
            {
                SelectedRecipientLabel.Text =
                    "Выбран ваш собственный ник (личное сообщение себе недоступно)";
            }
            else
            {
                SelectedRecipientLabel.Text =
                    $"Адресат личного сообщения: {selectedUser}";
            }
        }
        else
        {
            SelectedRecipientLabel.Text =
                "Адресат личного сообщения: не выбран (нажмите на пользователя справа)";
        }
    }

    private void OnMessageReceived(ChatMessage message)
    {
        Dispatcher.UIThread.Post(() =>
        {
            if (message.Type == "text" || message.Type == "system")
            {
                string time = message.Time.ToString("HH:mm:ss");

                string text = message.Type == "system"
                    ? $"[{time}] {message.Text}"
                    : $"[{time}] {message.Nick}: {message.Text}";

                AddMessage(text, isPrivate: false);
            }
            else if (message.Type == "private")
            {
                string time = message.Time.ToString("HH:mm:ss");

                string text = message.Nick.Equals(
                    _nick,
                    StringComparison.OrdinalIgnoreCase)
                    ? $"🔒 [{time}] [ЛИЧНОЕ для {message.Target}] {message.Text}"
                    : $"🔒 [{time}] [ЛИЧНОЕ от {message.Nick}] {message.Text}";

                AddMessage(text, isPrivate: true);
            }
            else if (message.Type == "users")
            {
                string? previouslySelected = UsersList.SelectedItem as string;

                _users.Clear();

                if (message.Users != null)
                {
                    foreach (string user in message.Users)
                    {
                        _users.Add(user);
                    }
                }

                if (!string.IsNullOrEmpty(previouslySelected)
                    && _users.Contains(previouslySelected))
                {
                    UsersList.SelectedItem = previouslySelected;
                }
            }
        });
    }

    private void AddMessage(string message, bool isPrivate = false)
    {
        var item = new ChatDisplayItem
        {
            Text = message,
            IsPrivate = isPrivate
        };

        _messages.Add(item);
        MessagesList.ScrollIntoView(item);
    }

    private async void SendButton_Click(object? sender, RoutedEventArgs e)
    {
        await SendMessageAsync();
    }

    private async void MessageInput_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            await SendMessageAsync();
        }
    }

    private async Task SendMessageAsync()
    {
        string text = MessageInput.Text?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(text))
            return;

        try
        {
            await _chatService.SendAsync(new ChatMessage
            {
                Type = "text",
                Text = text,
                Time = DateTime.Now
            });

            MessageInput.Text = "";
        }
        catch (Exception ex)
        {
            AddMessage("Ошибка отправки: " + ex.Message);
        }
    }

    private async void PrivateButton_Click(object? sender, RoutedEventArgs e)
    {
        if (UsersList.SelectedItem is not string target)
        {
            AddMessage("Выберите пользователя в списке справа.");
            return;
        }

        if (target.Equals(_nick, StringComparison.OrdinalIgnoreCase))
        {
            AddMessage("Нельзя отправить личное сообщение самому себе.");
            return;
        }

        string text = MessageInput.Text?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(text))
            return;

        try
        {
            await _chatService.SendAsync(new ChatMessage
            {
                Type = "private",
                Nick = _nick,
                Text = text,
                Target = target,
                Time = DateTime.Now
            });

            MessageInput.Text = "";
        }
        catch (Exception ex)
        {
            AddMessage("Ошибка отправки: " + ex.Message);
        }
    }

    private void OnConnectionError(string error)
    {
        Dispatcher.UIThread.Post(() =>
        {
            AddMessage(error);
        });
    }

    protected override void OnClosed(EventArgs e)
    {
        _chatService.MessageReceived -= OnMessageReceived;
        _chatService.ConnectionError -= OnConnectionError;

        _chatService.Close();

        base.OnClosed(e);
    }
}
