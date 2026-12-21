
using System.Net.Sockets;
using System.IO;

namespace InternshipTracker.UI.Services;

public class NotificationClient
{
    private TcpClient? _client;
    private CancellationTokenSource? _cts;

    public event Action<string>? NotificationReceived;

    public async Task ConnectAsync(string host = "127.0.0.1", int port = 5000)
    {
        _client = new TcpClient();
        await _client.ConnectAsync(host, port);

        _cts = new CancellationTokenSource();

        _ = ReceiveNotificationsAsync(_cts.Token);
    }

    private async Task ReceiveNotificationsAsync(CancellationToken token)
    {
        try
        {
            using NetworkStream stream = _client!.GetStream();
            using StreamReader reader = new StreamReader(stream);

            while (!token.IsCancellationRequested)
            {
                string? message = await reader.ReadLineAsync(token);

                if (message == null)
                    break;

                NotificationReceived?.Invoke(message);
            }
        }
        catch (OperationCanceledException)
        {
            // Connection was stopped.
        }
        catch (Exception ex)
        {
            NotificationReceived?.Invoke($"Connection error: {ex.Message}");
        }
    }

    public void Disconnect()
    {
        _cts?.Cancel();
        _client?.Close();
        _cts?.Dispose();
        _client?.Dispose();

        _cts = null;
        _client = null;
    }
}
