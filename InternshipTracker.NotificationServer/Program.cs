
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

const int port = 5000;

string? secretValue =
    Environment.GetEnvironmentVariable("INTERNSHIP_NOTIFICATION_SECRET");

if (string.IsNullOrWhiteSpace(secretValue) ||
    Encoding.UTF8.GetByteCount(secretValue) < 32)
{
    Console.WriteLine(
        "ERROR: INTERNSHIP_NOTIFICATION_SECRET is missing or invalid.");
    return;
}

byte[] secret = Encoding.UTF8.GetBytes(secretValue);

var listener = new TcpListener(IPAddress.Any, port);

// Each user can have multiple connected application instances.
var clients =
    new ConcurrentDictionary<int,
        ConcurrentDictionary<Guid, ClientConnection>>();

try
{
    listener.Start();

    Console.WriteLine(
        $"Internship Tracker Notification Server started on port {port}.");

    while (true)
    {
        TcpClient client = await listener.AcceptTcpClientAsync();
        _ = HandleClientAsync(client);
    }
}
catch (Exception ex)
{
    Console.WriteLine($"Server error: {ex.Message}");
}
finally
{
    listener.Stop();

    foreach (var userConnections in clients.Values)
    {
        foreach (var connection in userConnections.Values)
            connection.Dispose();
    }

    clients.Clear();
}

async Task HandleClientAsync(TcpClient client)
{
    int? registeredUserId = null;
    Guid connectionId = Guid.NewGuid();
    ClientConnection? registeredConnection = null;

    try
    {
        using NetworkStream stream = client.GetStream();

        using var reader = new StreamReader(
            stream,
            Encoding.UTF8,
            leaveOpen: true);

        string? firstLine = await reader.ReadLineAsync();

        if (string.IsNullOrWhiteSpace(firstLine))
            return;

        if (firstLine.StartsWith(
            "REGISTER|",
            StringComparison.Ordinal))
        {
            string token = firstLine["REGISTER|".Length..];

            if (!TryValidateNotificationToken(
                token, secret, out int userId))
            {
                Console.WriteLine("Rejected invalid client registration.");
                return;
            }

            registeredConnection = new ClientConnection(client);

            var userConnections = clients.GetOrAdd(
                userId,
                _ => new ConcurrentDictionary<Guid, ClientConnection>());

            userConnections[connectionId] = registeredConnection;
            registeredUserId = userId;

            Console.WriteLine(
                $"Authenticated connection for user {userId}.");

            while (await reader.ReadLineAsync() != null)
            {
                // Keep the authenticated client connection alive.
            }

            return;
        }

        if (!firstLine.StartsWith(
            "PUBLISH|",
            StringComparison.Ordinal))
        {
            Console.WriteLine("Rejected unauthenticated publisher.");
            return;
        }

        string signedPayload = firstLine["PUBLISH|".Length..];

        if (!TryValidatePublisherMessage(
            signedPayload,
            secret,
            out string payload))
        {
            Console.WriteLine("Rejected invalid publisher signature.");
            return;
        }

        using JsonDocument document = JsonDocument.Parse(payload);
        JsonElement root = document.RootElement;

        if (root.TryGetProperty(
            "EventType",
            out JsonElement eventTypeElement) &&
            eventTypeElement.ValueKind == JsonValueKind.String &&
            eventTypeElement.GetString() == "DATA_CHANGED")
        {
            // Broadcast only authenticated data-change events.
            await BroadcastAsync(payload);

            Console.WriteLine("Authenticated data-change event broadcast.");
            return;
        }

        if (!root.TryGetProperty(
            "UserId",
            out JsonElement userIdElement) ||
            userIdElement.ValueKind != JsonValueKind.Number ||
            !userIdElement.TryGetInt32(out int recipientUserId) ||
            recipientUserId <= 0)
        {
            Console.WriteLine("Rejected notification with invalid recipient.");
            return;
        }

        if (clients.TryGetValue(
            recipientUserId,
            out var recipientConnections))
        {
            foreach (var connection in recipientConnections.Values)
            {
                try
                {
                    await connection.SendAsync(payload);
                }
                catch (Exception ex)
                {
                    Console.WriteLine(
                        $"Delivery to user {recipientUserId} failed: {ex.Message}");
                }
            }
        }
    }
    catch (JsonException)
    {
        Console.WriteLine("Rejected malformed notification JSON.");
    }
    catch (IOException ex)
    {
        Console.WriteLine($"Client communication error: {ex.Message}");
    }
    catch (ObjectDisposedException)
    {
        // Connection was closed.
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Client error: {ex.Message}");
    }
    finally
    {
        if (registeredUserId.HasValue &&
            registeredConnection != null &&
            clients.TryGetValue(
                registeredUserId.Value,
                out var userConnections))
        {
            userConnections.TryRemove(connectionId, out _);

            if (userConnections.IsEmpty)
                clients.TryRemove(registeredUserId.Value, out _);

            registeredConnection.Dispose();
        }

        client.Dispose();
    }
}

async Task BroadcastAsync(string payload)
{
    foreach (var userConnections in clients.Values)
    {
        foreach (var connection in userConnections.Values)
        {
            try
            {
                await connection.SendAsync(payload);
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    $"Broadcast delivery failed: {ex.Message}");
            }
        }
    }
}

bool TryValidatePublisherMessage(
    string signedPayload,
    byte[] secretKey,
    out string payload)
{
    payload = string.Empty;

    try
    {
        int separator = signedPayload.IndexOf('.');

        if (separator <= 0 ||
            separator != signedPayload.LastIndexOf('.') ||
            separator == signedPayload.Length - 1)
            return false;

        string encodedPayload = signedPayload[..separator];
        string encodedSignature = signedPayload[(separator + 1)..];

        byte[] suppliedSignature =
            Base64UrlDecode(encodedSignature);

        byte[] expectedSignature;

        using (var hmac = new HMACSHA256(secretKey))
        {
            expectedSignature = hmac.ComputeHash(
                Encoding.UTF8.GetBytes(encodedPayload));
        }

        if (suppliedSignature.Length != expectedSignature.Length ||
            !CryptographicOperations.FixedTimeEquals(
                suppliedSignature,
                expectedSignature))
            return false;

        payload = Encoding.UTF8.GetString(
            Base64UrlDecode(encodedPayload));

        return true;
    }
    catch (FormatException)
    {
        return false;
    }
    catch (CryptographicException)
    {
        return false;
    }
}

bool TryValidateNotificationToken(
    string token,
    byte[] secretKey,
    out int userId)
{
    userId = 0;

    try
    {
        if (string.IsNullOrWhiteSpace(token))
            return false;

        int separatorIndex = token.IndexOf('.');

        if (separatorIndex <= 0 ||
            separatorIndex != token.LastIndexOf('.') ||
            separatorIndex == token.Length - 1)
            return false;

        string encodedPayload = token[..separatorIndex];
        string encodedSignature = token[(separatorIndex + 1)..];

        byte[] suppliedSignature =
            Base64UrlDecode(encodedSignature);

        byte[] expectedSignature;

        using (var hmac = new HMACSHA256(secretKey))
        {
            expectedSignature = hmac.ComputeHash(
                Encoding.UTF8.GetBytes(encodedPayload));
        }

        if (suppliedSignature.Length != expectedSignature.Length ||
            !CryptographicOperations.FixedTimeEquals(
                suppliedSignature,
                expectedSignature))
            return false;

        byte[] payloadBytes = Base64UrlDecode(encodedPayload);

        NotificationTokenPayload? tokenPayload =
            JsonSerializer.Deserialize<NotificationTokenPayload>(
                payloadBytes);

        if (tokenPayload == null ||
            tokenPayload.UserId <= 0 ||
            tokenPayload.ExpiresAt <=
                DateTimeOffset.UtcNow.ToUnixTimeSeconds())
            return false;

        userId = tokenPayload.UserId;
        return true;
    }
    catch (FormatException)
    {
        return false;
    }
    catch (JsonException)
    {
        return false;
    }
    catch (CryptographicException)
    {
        return false;
    }
}

byte[] Base64UrlDecode(string value)
{
    string base64 = value
        .Replace('-', '+')
        .Replace('_', '/');

    switch (base64.Length % 4)
    {
        case 0:
            break;
        case 2:
            base64 += "==";
            break;
        case 3:
            base64 += "=";
            break;
        default:
            throw new FormatException("Invalid Base64Url value.");
    }

    return Convert.FromBase64String(base64);
}

sealed class NotificationTokenPayload
{
    public int UserId { get; set; }
    public long ExpiresAt { get; set; }
}

sealed class ClientConnection : IDisposable
{
    public TcpClient Client { get; }

    private readonly SemaphoreSlim _sendLock = new(1, 1);

    public ClientConnection(TcpClient client)
    {
        Client = client;
    }

    public async Task SendAsync(string message)
    {
        await _sendLock.WaitAsync();

        try
        {
            NetworkStream stream = Client.GetStream();

            byte[] data = Encoding.UTF8.GetBytes(message + "\n");
            await stream.WriteAsync(data);
        }
        finally
        {
            _sendLock.Release();
        }
    }

    public void Dispose()
    {
        Client.Dispose();
        _sendLock.Dispose();
    }
}
