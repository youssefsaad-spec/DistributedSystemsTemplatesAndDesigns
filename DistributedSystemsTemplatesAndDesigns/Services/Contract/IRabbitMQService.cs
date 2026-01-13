using DistributedSystemsTemplatesAndDesigns.Models;

namespace DistributedSystemsTemplatesAndDesigns.Services.Contract
{
    public interface IRabbitMQService : IDisposable
    {
        Task CreateExchangeAsync(string exchangeName, string exchangeType = "direct", bool durable = true, bool autoDelete = false);
        Task CreateQueueAsync(string queueName, bool durable = true, bool exclusive = false, bool autoDelete = false);
        Task BindQueueToExchangeAsync(string queueName, string exchangeName, string routingKey = "");
        Task SendMessageAsync(string exchangeName, string routingKey, object message, string? queueName = null);
        Task SendMessageAsync<T>(string exchangeName, string routingKey, T message, string? queueName = null) where T : class;
        Task<bool> ExchangeExistsAsync(string exchangeName);
        Task<bool> QueueExistsAsync(string queueName);
        Task DeleteExchangeAsync(string exchangeName, bool ifUnused = false);
        Task DeleteQueueAsync(string queueName, bool ifUnused = false, bool ifEmpty = false);

        // New receiving methods
        Task<T?> ReceiveMessageAsync<T>(string queueName, TimeSpan? timeout = null) where T : class;
        Task<string?> ReceiveRawMessageAsync(string queueName, TimeSpan? timeout = null);
        Task StartConsumerAsync<T>(string queueName, Func<T, MessageContext, Task<bool>> messageHandler, ConsumerOptions? options = null) where T : class;
        Task StartConsumerAsync(string queueName, Func<string, MessageContext, Task<bool>> messageHandler, ConsumerOptions? options = null);
        Task StopConsumerAsync(string consumerTag);
        Task StopAllConsumersAsync();
    }
}
