using System.Net;
using System.Net.WebSockets;
using System.Text;
using ConsoleApp1;

Console.WriteLine("WebSocket Demo");
Console.WriteLine("==============");
Console.WriteLine("1. Run Server");
Console.WriteLine("2. Run Client");
Console.Write("Select option (1 or 2): ");

var choice = Console.ReadLine();

if (choice == "2")
{
    await WebSocketClient.Run();
}
else
{
    await RunServer();
}

async Task RunServer()
{
    Console.WriteLine("\nStarting WebSocket Server...");

    var listener = new HttpListener();
    listener.Prefixes.Add("http://localhost:8080/");
    listener.Start();
    Console.WriteLine("WebSocket server is listening on ws://localhost:8080/");
    Console.WriteLine("Press Ctrl+C to stop the server.");

    while (true)
    {
        var context = await listener.GetContextAsync();

        if (context.Request.IsWebSocketRequest)
        {
            var webSocketContext = await context.AcceptWebSocketAsync(null);
            var webSocket = webSocketContext.WebSocket;

            Console.WriteLine("Client connected!");

            _ = Task.Run(async () => await HandleWebSocketConnection(webSocket));
        }
        else
        {
            context.Response.StatusCode = 400;
            context.Response.Close();
        }
    }
}

async Task HandleWebSocketConnection(WebSocket webSocket)
{
    var buffer = new byte[1024 * 4];
    var waitingForQuitConfirmation = false;

    try
    {
        // Send welcome message
        var welcomeMessage = Encoding.UTF8.GetBytes("Welcome to the WebSocket server!");
        await webSocket.SendAsync(new ArraySegment<byte>(welcomeMessage),
            WebSocketMessageType.Text, true, CancellationToken.None);

        while (webSocket.State == WebSocketState.Open)
        {
            var result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer),
                CancellationToken.None);

            if (result.MessageType == WebSocketMessageType.Close)
            {
                await webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure,
                    "Closing", CancellationToken.None);
                Console.WriteLine("Client disconnected.");
            }
            else
            {
                var receivedMessage = Encoding.UTF8.GetString(buffer, 0, result.Count);
                Console.WriteLine($"Received: {receivedMessage}");

                string response;

                if (waitingForQuitConfirmation)
                {
                    if (receivedMessage.Equals("yes", StringComparison.OrdinalIgnoreCase))
                    {
                        response = "Goodbye! Connection will be closed.";
                        var goodbyeBytes = Encoding.UTF8.GetBytes(response);
                        await webSocket.SendAsync(new ArraySegment<byte>(goodbyeBytes),
                            WebSocketMessageType.Text, true, CancellationToken.None);

                        await webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure,
                            "Client quit", CancellationToken.None);
                        Console.WriteLine("Client quit - connection closed.");
                        break;
                    }
                    else
                    {
                        response = "Quit cancelled. Continue chatting!";
                        waitingForQuitConfirmation = false;
                    }
                }
                else if (receivedMessage.Equals("Quit", StringComparison.OrdinalIgnoreCase))
                {
                    response = "Are you sure you want to quit? Please confirm.";
                    waitingForQuitConfirmation = true;
                }
                else
                {
                    // Echo the message back
                    response = $"Echo: {receivedMessage}";
                }

                var responseBytes = Encoding.UTF8.GetBytes(response);
                await webSocket.SendAsync(new ArraySegment<byte>(responseBytes),
                    WebSocketMessageType.Text, true, CancellationToken.None);
            }
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error: {ex.Message}");
    }
    finally
    {
        webSocket?.Dispose();
    }
}
