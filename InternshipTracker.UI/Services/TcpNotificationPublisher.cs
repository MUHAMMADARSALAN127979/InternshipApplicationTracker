
using System.Net.Sockets;
using System.Text;
using InternshipTracker.Business.Abstractions;

namespace InternshipTracker.UI.Services;

public class TcpNotificationPublisher : INotificationPublisher
{
    public async Task PublishAsync(string message)
    {
        try
        {
            using var client = new TcpClient();
            await client.ConnectAsync("127.0.0.1", 5000);

            using NetworkStream stream = client.GetStream();

            byte[] data = Encoding.UTF8.GetBytes(message);

            await stream.WriteAsync(data);
        }
        catch (Exception ex)
        {
            // Notification failure must not undo a saved application status.
            System.Diagnostics.Debug.WriteLine(
                $"Notification failed: {ex.Message}");
        }
    }
}
