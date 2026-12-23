
using System;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace InternshipTracker.UI.Services;

public class NotificationClient : IDisposable
{
    private TcpClient? _client;
    private CancellationTokenSource? _cts;

    public event Action<string>? NotificationReceived;

    public async Task ConnectAsync(
        string notificationToken,
        string host = "127.0.0.1",
        int port = 5000)
    {
        if (string.IsNullOrWhiteSpace(notificationToken))
        {
            throw new ArgumentException(
                "Notification token is required.",
                nameof(notificationToken));
        }

        Disconnect();

        _client = new TcpClient();

        try
        {
            await _client.ConnectAsync(host, port);

            _cts = new CancellationTokenSource();

            NetworkStream stream = _client.GetStream();

            // Register using the signed token.
            string registrationMessage =
                $"REGISTER|{notificationToken}\n";

            byte[] registrationData =
                Encoding.UTF8.GetBytes(registrationMessage);

            await stream.WriteAsync(
                registrationData,
                _cts.Token);

            // Start receiving notifications.
            _ = ReceiveNotificationsAsync(_cts.Token);
        }
        catch
        {
            Disconnect();
            throw;
        }
    }

    private async Task ReceiveNotificationsAsync(
        CancellationToken token)
    {
        try
        {
            if (_client == null)
                return;

            using NetworkStream stream = _client.GetStream();

            using StreamReader reader =
                new StreamReader(stream, Encoding.UTF8);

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
            // Expected when the dashboard closes.
        }
        catch (ObjectDisposedException)
        {
            // Expected when the connection is disposed.
        }
        catch (Exception ex)
        {
            if (!token.IsCancellationRequested)
            {
                NotificationReceived?.Invoke(
                    $"Connection error: {ex.Message}");
            }
        }
    }

    public void Disconnect()
    {
        try
        {
            _cts?.Cancel();

            _client?.Close();
            _client?.Dispose();

            _cts?.Dispose();
        }
        finally
        {
            _cts = null;
            _client = null;
        }
    }

    public void Dispose()
    {
        Disconnect();
    }
}
