
using System;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Collections.Concurrent;
using ChatClient.Models;

namespace ChatClient.Services
{
    public class ChatClientService
    {
        private TcpClient? _client;
        private StreamReader? _reader;
        private StreamWriter? _writer;

        private readonly object _sendLock = new();
        private readonly object _eventLock = new();

        private readonly ConcurrentQueue<ChatMessage> _pendingMessages = new();

        public event Action<ChatMessage>? MessageReceived;
        public event Action<string>? ConnectionError;
        public event Action? Disconnected;

        public void ProcessPendingMessages()
        {
            lock (_eventLock)
            {
                while (_pendingMessages.TryDequeue(out ChatMessage? message))
                {
                    MessageReceived?.Invoke(message);
                }
            }
        }

        private void PublishMessage(ChatMessage message)
        {
            lock (_eventLock)
            {
                if (MessageReceived == null)
                {
                    _pendingMessages.Enqueue(message);
                }
                else
                {
                    MessageReceived.Invoke(message);
                }
            }
        }

        public async Task ConnectAsync(string ip, int port, string nick)
        {
            try
            {
                _client = new TcpClient();
                await _client.ConnectAsync(ip, port);

                NetworkStream stream = _client.GetStream();

                _reader = new StreamReader(stream, Encoding.UTF8);
                _writer = new StreamWriter(
                    stream,
                    new UTF8Encoding(false))
                {
                    AutoFlush = true
                };

                await SendAsync(new ChatMessage
                {
                    Type = "join",
                    Nick = nick,
                    Time = DateTime.Now
                });

                _ = Task.Run(ReceiveLoopAsync);
            }
            catch (Exception ex)
            {
                Close();
                ConnectionError?.Invoke(
                    "Не удалось подключиться: " + ex.Message);
                throw;
            }
        }

        public Task SendAsync(ChatMessage message)
        {
            lock (_sendLock)
            {
                if (_writer == null)
                {
                    throw new InvalidOperationException(
                        "Нет подключения к серверу.");
                }

                _writer.WriteLine(JsonSerializer.Serialize(message));
            }

            return Task.CompletedTask;
        }

        private async Task ReceiveLoopAsync()
        {
            try
            {
                while (_reader != null)
                {
                    string? line = await _reader.ReadLineAsync();

                    if (line == null)
                        break;

                    ChatMessage? message =
                        JsonSerializer.Deserialize<ChatMessage>(line);

                    if (message != null)
                    {
                        PublishMessage(message);
                    }
                }
            }
            catch (Exception ex)
            {
                ConnectionError?.Invoke(
                    "Ошибка соединения: " + ex.Message);
            }
            finally
            {
                Close();
                Disconnected?.Invoke();
            }
        }

        public void Close()
        {
            try
            {
                _client?.Close();
            }
            catch
            {
                // Игнорируем ошибки закрытия.
            }

            _reader = null;
            _writer = null;
            _client = null;
        }
    }
}
