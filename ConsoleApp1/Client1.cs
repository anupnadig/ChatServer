using System.Net.WebSockets;
using System.Text;

namespace ConsoleApp1;

public class WebSocketClient
{
    public static async Task Run()
    {
        Console.WriteLine("WebSocket Client");
        Console.WriteLine("================");

        var client = new ClientWebSocket();

        try
        {
            Console.WriteLine("Connecting to WebSocket server...");
            await client.ConnectAsync(new Uri("ws://localhost:8080/"), CancellationToken.None);
            Console.WriteLine("Connected to server!");
            Console.WriteLine("Type your messages (type 'Quit' to exit)");
            Console.WriteLine();

            // Start receiving messages in a background task
            var receiveTask = Task.Run(async () => await ReceiveMessages(client));

            // Main loop for sending messages
            while (client.State == WebSocketState.Open)
            {
                Console.Write("You: ");
                var message = Console.ReadLine();

                if (string.IsNullOrEmpty(message))
                    continue;

                await SendMessage(client, message);

                if (message.Equals("Quit", StringComparison.OrdinalIgnoreCase))
                {
                    Console.Write("Are you sure you want to quit? (yes/no): ");
                    var confirmation = Console.ReadLine();

                    await SendMessage(client, confirmation ?? "no");

                    if (confirmation?.Equals("yes", StringComparison.OrdinalIgnoreCase) == true)
                    {
                        Console.WriteLine("Closing connection...");
                        await client.CloseAsync(WebSocketCloseStatus.NormalClosure, "Client closing", CancellationToken.None);
                        break;
                    }
                }
            }

            await receiveTask;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
        }
        finally
        {
            client?.Dispose();
            Console.WriteLine("Disconnected from server.");
            Console.WriteLine("Press any key to exit...");
            Console.ReadKey();
        }
    }

    private static async Task SendMessage(ClientWebSocket webSocket, string message)
    {
        var bytes = Encoding.UTF8.GetBytes(message);
        await webSocket.SendAsync(new ArraySegment<byte>(bytes),
            WebSocketMessageType.Text, true, CancellationToken.None);
    }

    private static async Task ReceiveMessages(ClientWebSocket webSocket)
    {
        var buffer = new byte[1024 * 4];

        try
        {
            while (webSocket.State == WebSocketState.Open)
            {
                var result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);

                if (result.MessageType == WebSocketMessageType.Close)
                {
                    Console.WriteLine("\nServer closed the connection.");
                    break;
                }
                else if (result.MessageType == WebSocketMessageType.Text)
                {
                    var receivedMessage = Encoding.UTF8.GetString(buffer, 0, result.Count);
                    Console.WriteLine($"\nServer: {receivedMessage}");
                    Console.Write("You: ");
                }
            }
        }
        catch (Exception ex)
        {
            if (webSocket.State == WebSocketState.Open)
            {
                Console.WriteLine($"\nReceive error: {ex.Message}");
            }
        }
    }
}
