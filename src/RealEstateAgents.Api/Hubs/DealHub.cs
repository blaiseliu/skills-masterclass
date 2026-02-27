using Microsoft.AspNetCore.SignalR;

namespace RealEstateAgents.Api.Hubs;

/// <summary>
/// SignalR hub for real-time deal analysis updates.
/// </summary>
public class DealHub : Hub
{
    private readonly ILogger<DealHub> _logger;

    public DealHub(ILogger<DealHub> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Join a group for a specific deal to receive updates.
    /// </summary>
    public async Task JoinDealGroup(string dealId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"deal:{dealId}");
        _logger.LogInformation("Client {ConnectionId} joined deal group {DealId}",
            Context.ConnectionId, dealId);

        await Clients.Caller.SendAsync("JoinedGroup", new { dealId, timestamp = DateTime.UtcNow });
    }

    /// <summary>
    /// Leave a deal group.
    /// </summary>
    public async Task LeaveDealGroup(string dealId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"deal:{dealId}");
        _logger.LogInformation("Client {ConnectionId} left deal group {DealId}",
            Context.ConnectionId, dealId);
    }

    public override async Task OnConnectedAsync()
    {
        _logger.LogInformation("Client connected: {ConnectionId}", Context.ConnectionId);
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        _logger.LogInformation("Client disconnected: {ConnectionId}", Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }
}

/// <summary>
/// Service for broadcasting deal progress to connected clients.
/// </summary>
public class DealProgressBroadcaster
{
    private readonly IHubContext<DealHub> _hubContext;
    private readonly ILogger<DealProgressBroadcaster> _logger;

    public DealProgressBroadcaster(
        IHubContext<DealHub> hubContext,
        ILogger<DealProgressBroadcaster> logger)
    {
        _hubContext = hubContext;
        _logger = logger;
    }

    public async Task BroadcastAgentStarted(string dealId, string agentName)
    {
        _logger.LogDebug("Broadcasting agent started: {Agent} for deal {DealId}", agentName, dealId);

        await _hubContext.Clients.Group($"deal:{dealId}")
            .SendAsync("AgentStarted", new
            {
                dealId,
                agentName,
                timestamp = DateTimeOffset.UtcNow
            });
    }

    public async Task BroadcastAgentProgress(string dealId, string agentName, string status)
    {
        await _hubContext.Clients.Group($"deal:{dealId}")
            .SendAsync("AgentProgress", new
            {
                dealId,
                agentName,
                status,
                timestamp = DateTimeOffset.UtcNow
            });
    }

    public async Task BroadcastAgentComplete(string dealId, string agentName, decimal confidence)
    {
        _logger.LogDebug("Broadcasting agent complete: {Agent} for deal {DealId}", agentName, dealId);

        await _hubContext.Clients.Group($"deal:{dealId}")
            .SendAsync("AgentComplete", new
            {
                dealId,
                agentName,
                confidence,
                timestamp = DateTimeOffset.UtcNow
            });
    }

    public async Task BroadcastDealComplete(string dealId, object result)
    {
        _logger.LogInformation("Broadcasting deal complete: {DealId}", dealId);

        await _hubContext.Clients.Group($"deal:{dealId}")
            .SendAsync("DealComplete", new
            {
                dealId,
                result,
                timestamp = DateTimeOffset.UtcNow
            });
    }

    public async Task BroadcastError(string dealId, string errorMessage)
    {
        _logger.LogWarning("Broadcasting error for deal {DealId}: {Error}", dealId, errorMessage);

        await _hubContext.Clients.Group($"deal:{dealId}")
            .SendAsync("DealError", new
            {
                dealId,
                error = errorMessage,
                timestamp = DateTimeOffset.UtcNow
            });
    }
}
