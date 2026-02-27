using System.Runtime.CompilerServices;
using System.Threading.Channels;

namespace RealEstateAgents.Core.Communication;

/// <summary>
/// Channel for message passing between agents.
/// </summary>
public class MessageChannel
{
    private readonly Channel<AgentMessage> _channel;

    public MessageChannel()
    {
        _channel = Channel.CreateUnbounded<AgentMessage>(new UnboundedChannelOptions
        {
            SingleReader = false,
            SingleWriter = false
        });
    }

    /// <summary>
    /// Publish a message to the channel.
    /// </summary>
    public async Task PublishAsync(AgentMessage message, CancellationToken cancellationToken = default)
    {
        await _channel.Writer.WriteAsync(message, cancellationToken);
    }

    /// <summary>
    /// Subscribe to messages for a specific agent.
    /// </summary>
    public async IAsyncEnumerable<AgentMessage> Subscribe(
        string agentName,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var message in _channel.Reader.ReadAllAsync(cancellationToken))
        {
            if (message.ToAgent == agentName || message.ToAgent == "*")
            {
                yield return message;
            }
        }
    }

    /// <summary>
    /// Read all messages from the channel.
    /// </summary>
    public IAsyncEnumerable<AgentMessage> ReadAllAsync(CancellationToken cancellationToken = default)
    {
        return _channel.Reader.ReadAllAsync(cancellationToken);
    }

    /// <summary>
    /// Try to read a message immediately.
    /// </summary>
    public bool TryRead(out AgentMessage? message)
    {
        return _channel.Reader.TryRead(out message);
    }
}
