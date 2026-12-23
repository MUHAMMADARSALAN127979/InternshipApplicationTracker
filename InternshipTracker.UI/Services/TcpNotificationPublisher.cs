
using System.Diagnostics;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using InternshipTracker.Business.Abstractions;

namespace InternshipTracker.UI.Services;

public class TcpNotificationPublisher : INotificationPublisher
{
    public async Task PublishAsync(string message)
    {
        try
        {
            string? secretValue =
                Environment.GetEnvironmentVariable(
                    "INTERNSHIP_NOTIFICATION_SECRET");

            if (string.IsNullOrWhiteSpace(secretValue) ||
                Encoding.UTF8.GetByteCount(secretValue) < 32)
            {
                Debug.WriteLine(
                    "Notification publisher secret is missing or invalid.");
                return;
            }

            byte[] secret = Encoding.UTF8.GetBytes(secretValue);

            string encodedPayload = Base64UrlEncode(
                Encoding.UTF8.GetBytes(message));

            byte[] signature;

            using (var hmac = new HMACSHA256(secret))
            {
                signature = hmac.ComputeHash(
                    Encoding.UTF8.GetBytes(encodedPayload));
            }

            string signedMessage =
                $"PUBLISH|{encodedPayload}.{Base64UrlEncode(signature)}\n";

            using var client = new TcpClient();

            await client.ConnectAsync("127.0.0.1", 5000);

            using NetworkStream stream = client.GetStream();

            byte[] data = Encoding.UTF8.GetBytes(signedMessage);

            await stream.WriteAsync(data);
        }
        catch (Exception ex)
        {
            // A notification failure must not undo a successful database save.
            Debug.WriteLine($"Notification failed: {ex.Message}");
        }
    }

    private static string Base64UrlEncode(byte[] data)
    {
        return Convert.ToBase64String(data)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }
}
