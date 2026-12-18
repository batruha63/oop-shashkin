using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Battleship;

public sealed class Connection : IDisposable
{
    private TcpListener? _listener;
    private TcpClient? _client;
    private StreamReader? _reader;
    private StreamWriter? _writer;
    private bool _disposed;

    public bool IsConnected => _client is { Connected: true };

    public async Task HostAsync(int port, CancellationToken ct = default)
    {
        _listener = new TcpListener(IPAddress.Any, port);
        _listener.Start();
        using var reg = ct.Register(() => _listener.Stop());
        _client = await _listener.AcceptTcpClientAsync(ct);
        _listener.Stop();
        AttachStreams(_client);
    }

    public async Task ConnectAsync(string host, int port, CancellationToken ct = default)
    {
        var client = new TcpClient();
        await client.ConnectAsync(host, port, ct);
        _client = client;
        AttachStreams(_client);
    }

    public async Task SendAsync(string line)
    {
        if (_writer is null || !IsConnected)
            throw new IOException("Нет подключения к сопернику");

        await _writer.WriteLineAsync(line);
        await _writer.FlushAsync();
    }

    public async Task<string?> ReceiveAsync()
    {
        if (_reader is null)
            return null;

        return await _reader.ReadLineAsync();
    }

    private void AttachStreams(TcpClient client)
    {
        var stream = client.GetStream();
        _reader = new StreamReader(stream, Encoding.UTF8);
        _writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true };
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        try { _listener?.Stop(); } catch { }
        try { _reader?.Dispose(); } catch { }
        try { _writer?.Dispose(); } catch { }
        try { _client?.Close(); } catch { }
    }
}
