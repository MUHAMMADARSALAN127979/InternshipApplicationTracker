
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

const int port = 5000;

var listener = new TcpListener(IPAddress.Any, port);
var clients = new ConcurrentDictionary<TcpClient, byte>();

listener.Start();

Console.WriteLine($"Internship Tracker Notification Server started on port {port}.");
Console.WriteLine("Waiting for clients...");

try
{
    while (true)
    {
        TcpClient client = await listener.AcceptTcpClientAsync();

        clients.TryAdd(client, 0);

        Console.WriteLine(
            $"Client connected: {client.Client.RemoteEndPoint}");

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

    foreach (var client in clients.Keys)
    {
        client.Dispose();
    }
}

async Task HandleClientAsync(TcpClient client)
{
    try
    {
        using NetworkStream stream = client.GetStream();
        byte[] buffer = new byte[1024];

        while (true)
        {
            int bytesRead = await stream.ReadAsync(buffer);

            if (bytesRead == 0)
                break;

            string message = Encoding.UTF8.GetString(
                buffer, 0, bytesRead);

            Console.WriteLine($"Received: {message}");

            await BroadcastNotificationAsync(message);
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Client error: {ex.Message}");
    }
    finally
    {
        clients.TryRemove(client, out _);
        client.Dispose();

        Console.WriteLine("Client disconnected.");
    }
}

async Task BroadcastNotificationAsync(string message)
{
    var notification = new
    {
        Type = "ApplicationStatusUpdated",
        Message = message,
        Timestamp = DateTime.UtcNow
    };

    string json = JsonSerializer.Serialize(notification) + "\n";
    byte[] data = Encoding.UTF8.GetBytes(json);

    foreach (var client in clients.Keys)
    {
        try
        {
            await client.GetStream().WriteAsync(data);
        }
        catch
        {
            clients.TryRemove(client, out _);
            client.Dispose();
        }
    }
}
