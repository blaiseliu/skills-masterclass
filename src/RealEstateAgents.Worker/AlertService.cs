using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RealEstateAgents.Core.Models;
using System.Threading.Channels;

namespace RealEstateAgents.Worker;

/// <summary>
/// Background service for sending notifications and alerts.
/// </summary>
public class AlertService : BackgroundService
{
    private readonly ILogger<AlertService> _logger;
    private readonly IAlertQueue _alertQueue;
    private readonly INotificationSender _notificationSender;

    public AlertService(
        ILogger<AlertService> logger,
        IAlertQueue alertQueue,
        INotificationSender notificationSender)
    {
        _logger = logger;
        _alertQueue = alertQueue;
        _notificationSender = notificationSender;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Alert Service starting");

        await foreach (var alert in _alertQueue.ReadAllAsync(stoppingToken))
        {
            try
            {
                await ProcessAlertAsync(alert, stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing alert {AlertId}", alert.Id);
            }
        }

        _logger.LogInformation("Alert Service stopping");
    }

    private async Task ProcessAlertAsync(Alert alert, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Processing {Type} alert for deal {DealId}",
            alert.Type, alert.DealId);

        switch (alert.Type)
        {
            case AlertType.NewOpportunity:
                await _notificationSender.SendAsync(
                    alert.UserId,
                    "New Investment Opportunity",
                    $"Property found: {alert.Message}",
                    cancellationToken);
                break;

            case AlertType.AnalysisComplete:
                await _notificationSender.SendAsync(
                    alert.UserId,
                    "Analysis Complete",
                    alert.Message,
                    cancellationToken);
                break;

            case AlertType.ApprovalRequired:
                await _notificationSender.SendAsync(
                    alert.UserId,
                    "Approval Required",
                    $"Deal {alert.DealId} requires your approval: {alert.Message}",
                    cancellationToken);
                break;

            case AlertType.PriceChange:
                await _notificationSender.SendAsync(
                    alert.UserId,
                    "Price Change Alert",
                    alert.Message,
                    cancellationToken);
                break;

            default:
                _logger.LogWarning("Unknown alert type: {Type}", alert.Type);
                break;
        }

        alert.SentAt = DateTimeOffset.UtcNow;
    }
}

public interface IAlertQueue
{
    IAsyncEnumerable<Alert> ReadAllAsync(CancellationToken cancellationToken);
    Task EnqueueAsync(Alert alert, CancellationToken cancellationToken = default);
}

public interface INotificationSender
{
    Task SendAsync(string userId, string subject, string message, CancellationToken cancellationToken = default);
}

public class Alert
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public AlertType Type { get; init; }
    public string DealId { get; init; } = "";
    public string UserId { get; init; } = "";
    public string Message { get; init; } = "";
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? SentAt { get; set; }
}

public enum AlertType
{
    NewOpportunity,
    AnalysisComplete,
    ApprovalRequired,
    PriceChange,
    Error
}

/// <summary>
/// Simple in-memory alert queue implementation.
/// </summary>
public class InMemoryAlertQueue : IAlertQueue
{
    private readonly Channel<Alert> _channel = Channel.CreateUnbounded<Alert>();

    public async Task EnqueueAsync(Alert alert, CancellationToken cancellationToken = default)
    {
        await _channel.Writer.WriteAsync(alert, cancellationToken);
    }

    public IAsyncEnumerable<Alert> ReadAllAsync(CancellationToken cancellationToken)
    {
        return _channel.Reader.ReadAllAsync(cancellationToken);
    }
}

/// <summary>
/// Simple notification sender that logs notifications.
/// </summary>
public class LoggingNotificationSender : INotificationSender
{
    private readonly ILogger<LoggingNotificationSender> _logger;

    public LoggingNotificationSender(ILogger<LoggingNotificationSender> logger)
    {
        _logger = logger;
    }

    public Task SendAsync(string userId, string subject, string message, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Notification for user {UserId}: [{Subject}] {Message}",
            userId, subject, message);

        // In production, this would send emails, SMS, push notifications, etc.
        return Task.CompletedTask;
    }
}
