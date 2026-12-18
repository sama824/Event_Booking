using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Grpc.Core;
using TicketCapacityService;

namespace BookingService.WebSockets;

public class WebSocketHandler
{
    private static readonly ConcurrentDictionary<
        string, ConcurrentDictionary<Guid, Subscriber>> _subscriptions = new();

    private readonly TicketCapacity.TicketCapacityClient _client;

    public WebSocketHandler(TicketCapacity.TicketCapacityClient client)
    {
        _client = client;
    }

    public async Task HandleAsync(WebSocket webSocket)
    {
        var message = await ReceiveMessageAsync(webSocket);

        if (message == null)
            return;

        SubscriptionRequest? subscription;

        try
        {
            subscription = JsonSerializer.Deserialize<SubscriptionRequest>(
                message,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
        }
        catch (JsonException)
        {
            await SendMessageAsync(webSocket, new
            {
                type = "error",
                message = "Invalid JSON format."
            });
            return;
        }

        if (subscription == null ||
            string.IsNullOrWhiteSpace(subscription.ResourceId))
        {
            await SendMessageAsync(webSocket, new
            {
                type = "error",
                message = "Invalid subscription request."
            });
            return;
        }

        AvailabilityResponse availability;

        try
        {
            availability = await _client.GetAvailabilityAsync(
                new AvailabilityRequest
                {
                    ResourceId = subscription.ResourceId
                });
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
        {
            await SendMessageAsync(webSocket, new
            {
                type = "error",
                message = "Resource not found."
            });
            return;
        }
        catch (RpcException)
        {
            await SendMessageAsync(webSocket, new
            {
                type = "error",
                message = "Ticket Capacity Service is unavailable."
            });
            return;
        }

        var subscriberId = Guid.NewGuid();
        var subscriber = new Subscriber(webSocket);

        var resourceSubscribers = _subscriptions.GetOrAdd(
            subscription.ResourceId,
            _ => new ConcurrentDictionary<Guid, Subscriber>());

        resourceSubscribers.TryAdd(subscriberId, subscriber);

        try
        {
            await SendMessageAsync(webSocket, new
            {
                type = "subscribed",
                resourceId = subscription.ResourceId,
                availableCapacity = availability.AvailableCapacity
            });

            while (webSocket.State == WebSocketState.Open)
            {
                var incomingMessage = await ReceiveMessageAsync(webSocket);

                if (incomingMessage == null)
                    break;
            }
        }
        finally
        {
            resourceSubscribers.TryRemove(subscriberId, out _);
        }
    }

    public static async Task NotifyResourceAsync(
        string resourceId,
        string transactionId,
        string eventType,
        int remainingCapacity)
    {
        if (!_subscriptions.TryGetValue(resourceId, out var subscribers))
            return;

        var notification = new
        {
            transactionId,
            resourceId,
            eventType,
            remainingCapacity
        };

        foreach (var item in subscribers)
        {
            var sent = await SendNotificationAsync(
                item.Value,
                notification);

            if (!sent)
                subscribers.TryRemove(item.Key, out _);
        }
    }
    private static async Task<string?> ReceiveMessageAsync(WebSocket webSocket)
    {
        var buffer = new byte[1024];

        using var stream = new MemoryStream();

        while (true)
        {
            var result = await webSocket.ReceiveAsync(
                new ArraySegment<byte>(buffer),
                CancellationToken.None);

            if (result.MessageType == WebSocketMessageType.Close)
            {
                if (webSocket.State == WebSocketState.CloseReceived)
                {
                    await webSocket.CloseOutputAsync(
                        WebSocketCloseStatus.NormalClosure,
                        "Connection closed",
                        CancellationToken.None);
                }

                return null;
            }

            if (result.MessageType != WebSocketMessageType.Text)
                return null;

            await stream.WriteAsync(buffer.AsMemory(0, result.Count));

            if (result.EndOfMessage)
                break;
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    private static async Task SendMessageAsync(
        WebSocket webSocket,
        object data)
    {
        var json = JsonSerializer.Serialize(data);
        var bytes = Encoding.UTF8.GetBytes(json);

        await webSocket.SendAsync(
            new ArraySegment<byte>(bytes),
            WebSocketMessageType.Text,
            true,
            CancellationToken.None);
    }

    private static async Task<bool> SendNotificationAsync(
        Subscriber subscriber,
        object data)
    {
        await subscriber.SendLock.WaitAsync();

        try
        {
            if (subscriber.WebSocket.State != WebSocketState.Open)
                return false;

            await SendMessageAsync(subscriber.WebSocket, data);
            return true;
        }
        catch (WebSocketException)
        {
            return false;
        }
        catch (ObjectDisposedException)
        {
            return false;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
        finally
        {
            subscriber.SendLock.Release();
        }
    }

    private sealed class Subscriber
    {
        public WebSocket WebSocket { get; }
        public SemaphoreSlim SendLock { get; } = new(1, 1);

        public Subscriber(WebSocket webSocket)
        {
            WebSocket = webSocket;
        }
    }
}

public class SubscriptionRequest
{
    public string ResourceId { get; set; } = string.Empty;
}