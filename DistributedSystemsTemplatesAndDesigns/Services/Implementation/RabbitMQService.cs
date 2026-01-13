namespace DistributedSystemsTemplatesAndDesigns.Services.Implementation
{
    using DistributedSystemsTemplatesAndDesigns.Models;
    using DistributedSystemsTemplatesAndDesigns.Services.Contract;
    using Polly;
    using Polly.Wrap;
    using RabbitMQ.Client;
    using RabbitMQ.Client.Events;
    using RabbitMQ.Client.Exceptions;
    using System.Collections.Concurrent;
    using System.Text;
    using System.Text.Json;

    public class RabbitMQService : IRabbitMQService
    {
        private readonly IConnection _connection;
        private readonly IChannel _channel;
        private readonly ILogger<RabbitMQService> _logger;
        private readonly ConcurrentDictionary<string, string> _activeConsumers = new();
        private bool _disposed = false;
        private AsyncPolicyWrap _policy;
        public RabbitMQService(RabbitMQConfiguration configuration, ILogger<RabbitMQService> logger)
        {
            _logger = logger;
            try
            {
                var factory = new ConnectionFactory()
                {
                    HostName = configuration.Host,
                    Port = configuration.Port,
                    UserName = configuration.UserName,
                    Password = configuration.Password,
                    VirtualHost = configuration.VirtualHost,
                    RequestedHeartbeat = TimeSpan.FromSeconds(configuration.RequestedHeartbeat),
                    AutomaticRecoveryEnabled = configuration.AutomaticRecoveryEnabled,
                    NetworkRecoveryInterval = configuration.NetworkRecoveryInterval
                };

                _connection = factory.CreateConnectionAsync().Result;
                _channel = _connection.CreateChannelAsync().Result;

                _logger.LogInformation("RabbitMQ connection established successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to establish RabbitMQ connection");
                throw;
            }
            var retryPolicy = Policy
                 .Handle<Exception>() // catch all exceptions from sending
                 .WaitAndRetryAsync(3, attempt => TimeSpan.FromSeconds(Math.Pow(2, attempt)),
                  (exception, timeSpan, attempt, context) =>
                  {
                      Console.WriteLine($"Retry {attempt} after {timeSpan.TotalSeconds}s due to {exception.Message}");
                  });

            // Define circuit breaker (opens after 5 consecutive failures for 30 seconds)
            var circuitBreakerPolicy = Policy
                .Handle<Exception>()
                .CircuitBreakerAsync(5, TimeSpan.FromSeconds(30),
                    onBreak: (exception, duration) =>
                    {
                        Console.WriteLine($"Circuit broken for {duration.TotalSeconds}s due to {exception.Message}");
                    },
                    onReset: () => Console.WriteLine("Circuit reset"),
                    onHalfOpen: () => Console.WriteLine("Circuit half-open, next call will test")
                );

            // Combine retry + circuit breaker
            _policy = Policy.WrapAsync(retryPolicy, circuitBreakerPolicy);
        }

        public async Task CreateExchangeAsync(string exchangeName, string exchangeType = "direct", bool durable = true, bool autoDelete = false)
        {
            if (string.IsNullOrEmpty(exchangeName))
                throw new ArgumentException("Exchange name cannot be null or empty", nameof(exchangeName));

            try
            {
                await Task.Run(async () =>
                {
                    await _channel.ExchangeDeclareAsync(
                        exchange: exchangeName,
                        type: exchangeType,
                        durable: durable,
                        autoDelete: autoDelete);
                });

                _logger.LogInformation("Exchange '{ExchangeName}' created successfully with type '{ExchangeType}'", exchangeName, exchangeType);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create exchange '{ExchangeName}'", exchangeName);
                throw;
            }
        }

        public async Task CreateQueueAsync(string queueName, bool durable = true, bool exclusive = false, bool autoDelete = false)
        {
            if (string.IsNullOrEmpty(queueName))
                throw new ArgumentException("Queue name cannot be null or empty", nameof(queueName));

            try
            {
                await Task.Run(async () =>
                {
                    await _channel.QueueDeclareAsync(
                        queue: queueName,
                        durable: durable,
                        exclusive: exclusive,
                        autoDelete: autoDelete);
                });

                _logger.LogInformation("Queue '{QueueName}' created successfully", queueName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create queue '{QueueName}'", queueName);
                throw;
            }
        }

        public async Task BindQueueToExchangeAsync(string queueName, string exchangeName, string routingKey = "")
        {
            if (string.IsNullOrEmpty(queueName))
                throw new ArgumentException("Queue name cannot be null or empty", nameof(queueName));
            if (string.IsNullOrEmpty(exchangeName))
                throw new ArgumentException("Exchange name cannot be null or empty", nameof(exchangeName));

            try
            {
                await Task.Run(async () =>
                {
                    await _channel.QueueBindAsync(
                        queue: queueName,
                        exchange: exchangeName,
                        routingKey: routingKey);
                });

                _logger.LogInformation("Queue '{QueueName}' bound to exchange '{ExchangeName}' with routing key '{RoutingKey}'",
                    queueName, exchangeName, routingKey);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to bind queue '{QueueName}' to exchange '{ExchangeName}'", queueName, exchangeName);
                throw;
            }
        }

        public async Task SendMessageAsync(string exchangeName, string routingKey, object message, string? queueName = null)
        {
            if (string.IsNullOrEmpty(exchangeName))
                throw new ArgumentException("Exchange name cannot be null or empty", nameof(exchangeName));
            if (message == null)
                throw new ArgumentNullException(nameof(message));

            await _policy.ExecuteAsync(async () =>
            {
                var messageJson = JsonSerializer.Serialize(message, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                });

                var body = Encoding.UTF8.GetBytes(messageJson);

                await Task.Run(() =>
                {
                    _channel.BasicPublishAsync(
                        exchange: exchangeName,
                        routingKey: routingKey,
                        body: body
                    );
                });

                _logger.LogInformation(
                    "Message sent to exchange '{ExchangeName}' with routing key '{RoutingKey}'",
                    exchangeName, routingKey
                );
            });
        }

        public async Task SendMessageAsync<T>(string exchangeName, string routingKey, T message, string? queueName = null) where T : class
        {
            await SendMessageAsync(exchangeName, routingKey, (object)message, queueName);
        }

        // NEW RECEIVING METHODS

        public async Task<T?> ReceiveMessageAsync<T>(string queueName, TimeSpan? timeout = null) where T : class
        {
            var rawMessage = await ReceiveRawMessageAsync(queueName, timeout);
            if (string.IsNullOrEmpty(rawMessage))
                return null;

            try
            {
                return JsonSerializer.Deserialize<T>(rawMessage, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                });
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Failed to deserialize message from queue '{QueueName}' to type '{TypeName}'", queueName, typeof(T).Name);
                return null;
            }
        }

        public async Task<string?> ReceiveRawMessageAsync(string queueName, TimeSpan? timeout = null)
        {
            if (string.IsNullOrEmpty(queueName))
                throw new ArgumentException("Queue name cannot be null or empty", nameof(queueName));

            try
            {
                return await Task.Run(async () =>
                {
                    var result = await _channel.BasicGetAsync(queueName, autoAck: true);
                    if (result == null)
                        return null;

                    var message = Encoding.UTF8.GetString(result.Body.ToArray());
                    _logger.LogInformation("Message received from queue '{QueueName}'. Message ID: {MessageId}",
                        queueName, result.BasicProperties?.MessageId);

                    return message;
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to receive message from queue '{QueueName}'", queueName);
                throw;
            }
        }

        public async Task StartConsumerAsync<T>(string queueName, Func<T, MessageContext, Task<bool>> messageHandler, ConsumerOptions? options = null) where T : class
        {
            await StartConsumerAsync(queueName, async (rawMessage, context) =>
            {
                try
                {
                    var deserializedMessage = JsonSerializer.Deserialize<T>(rawMessage, new JsonSerializerOptions
                    {
                        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                    });

                    if (deserializedMessage == null)
                    {
                        _logger.LogWarning("Failed to deserialize message to type '{TypeName}' from queue '{QueueName}'", typeof(T).Name, queueName);
                        return false;
                    }

                    return await messageHandler(deserializedMessage, context);
                }
                catch (JsonException ex)
                {
                    _logger.LogError(ex, "Failed to deserialize message to type '{TypeName}' from queue '{QueueName}'", typeof(T).Name, queueName);
                    return false;
                }
            }, options);
        }

        public async Task StartConsumerAsync(string queueName, Func<string, MessageContext, Task<bool>> messageHandler, ConsumerOptions? options = null)
        {
            if (string.IsNullOrEmpty(queueName))
                throw new ArgumentException("Queue name cannot be null or empty", nameof(queueName));

            options ??= new ConsumerOptions();

            try
            {
                await Task.Run(async () =>
                {
                    // Create consumer
                    var consumer = new AsyncEventingBasicConsumer(_channel);
                    var consumerTag = string.IsNullOrEmpty(options.ConsumerTag)
                        ? $"{queueName}-consumer-{Guid.NewGuid():N}"
                        : options.ConsumerTag;

                    consumer.ReceivedAsync += async (model, eventArgs) =>
                    {
                        var message = Encoding.UTF8.GetString(eventArgs.Body.ToArray());
                        var context = CreateMessageContext(eventArgs);

                        try
                        {
                            _logger.LogInformation("Processing message from queue '{QueueName}'. Message ID: {MessageId}",
                                queueName, context.MessageId);

                            var success = await messageHandler(message, context);

                            if (!options.AutoAck)
                            {
                                if (success)
                                {
                                    await _channel.BasicAckAsync(eventArgs.DeliveryTag, multiple: false);
                                    _logger.LogDebug("Message acknowledged for queue '{QueueName}'. Message ID: {MessageId}",
                                        queueName, context.MessageId);
                                }
                                else
                                {
                                    await HandleMessageFailure(eventArgs, options, queueName, context);
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Error processing message from queue '{QueueName}'. Message ID: {MessageId}",
                                queueName, context.MessageId);

                            if (!options.AutoAck)
                            {
                                await HandleMessageFailure(eventArgs, options, queueName, context);
                            }
                        }
                    };

                    // Start consuming
                    var actualConsumerTag = await _channel.BasicConsumeAsync(
                        queue: queueName,
                        autoAck: options.AutoAck,
                        consumerTag: consumerTag,
                        noLocal: false,
                        exclusive: options.Exclusive,
                        arguments: null,
                        consumer: consumer);

                    _activeConsumers.TryAdd(actualConsumerTag, queueName);
                    _logger.LogInformation("Consumer started for queue '{QueueName}' with tag '{ConsumerTag}'", queueName, actualConsumerTag);
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to start consumer for queue '{QueueName}'", queueName);
                throw;
            }
        }

        public async Task StopConsumerAsync(string consumerTag)
        {
            if (string.IsNullOrEmpty(consumerTag))
                throw new ArgumentException("Consumer tag cannot be null or empty", nameof(consumerTag));

            try
            {
                await Task.Run(async () =>
                {
                    await _channel.BasicCancelAsync(consumerTag);
                    _activeConsumers.TryRemove(consumerTag, out var queueName);
                    _logger.LogInformation("Consumer stopped. Tag: '{ConsumerTag}', Queue: '{QueueName}'", consumerTag, queueName);
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to stop consumer with tag '{ConsumerTag}'", consumerTag);
                throw;
            }
        }

        public async Task StopAllConsumersAsync()
        {
            var consumerTags = _activeConsumers.Keys.ToList();

            foreach (var consumerTag in consumerTags)
            {
                try
                {
                    await StopConsumerAsync(consumerTag);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to stop consumer with tag '{ConsumerTag}'", consumerTag);
                }
            }
        }

        // Existing methods continue...
        public async Task<bool> ExchangeExistsAsync(string exchangeName)
        {
            if (string.IsNullOrEmpty(exchangeName))
                return false;

            try
            {
                return await Task.Run(() =>
                {
                    try
                    {
                        _channel.ExchangeDeclarePassiveAsync(exchangeName);
                        return true;
                    }
                    catch (OperationInterruptedException)
                    {
                        return false;
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking if exchange '{ExchangeName}' exists", exchangeName);
                return false;
            }
        }

        public async Task<bool> QueueExistsAsync(string queueName)
        {
            if (string.IsNullOrEmpty(queueName))
                return false;

            try
            {
                return await Task.Run(async () =>
                {
                    try
                    {
                        await _channel.QueueDeclarePassiveAsync(queueName);
                        return true;
                    }
                    catch (OperationInterruptedException)
                    {
                        return false;
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking if queue '{QueueName}' exists", queueName);
                return false;
            }
        }

        public async Task DeleteExchangeAsync(string exchangeName, bool ifUnused = false)
        {
            if (string.IsNullOrEmpty(exchangeName))
                throw new ArgumentException("Exchange name cannot be null or empty", nameof(exchangeName));

            try
            {
                await Task.Run(async () =>
                {
                    await _channel.ExchangeDeleteAsync(exchangeName, ifUnused);
                });

                _logger.LogInformation("Exchange '{ExchangeName}' deleted successfully", exchangeName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete exchange '{ExchangeName}'", exchangeName);
                throw;
            }
        }

        public async Task DeleteQueueAsync(string queueName, bool ifUnused = false, bool ifEmpty = false)
        {
            if (string.IsNullOrEmpty(queueName))
                throw new ArgumentException("Queue name cannot be null or empty", nameof(queueName));

            try
            {
                await Task.Run(async () =>
                {
                    await _channel.QueueDeleteAsync(queueName, ifUnused, ifEmpty);
                });

                _logger.LogInformation("Queue '{QueueName}' deleted successfully", queueName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete queue '{QueueName}'", queueName);
                throw;
            }
        }

        // Helper methods for message handling
        private MessageContext CreateMessageContext(BasicDeliverEventArgs eventArgs)
        {
            return new MessageContext
            {
                MessageId = eventArgs.BasicProperties?.MessageId ?? string.Empty,
                CorrelationId = eventArgs.BasicProperties?.CorrelationId,
                ReplyTo = eventArgs.BasicProperties?.ReplyTo,
                Timestamp = eventArgs.BasicProperties?.Timestamp.UnixTime > 0
                    ? DateTimeOffset.FromUnixTimeSeconds(eventArgs.BasicProperties.Timestamp.UnixTime)
                    : DateTimeOffset.UtcNow,
                ContentType = eventArgs.BasicProperties?.ContentType ?? string.Empty,
                RoutingKey = eventArgs.RoutingKey,
                Exchange = eventArgs.Exchange,
                DeliveryTag = eventArgs.DeliveryTag,
                Redelivered = eventArgs.Redelivered,
                Headers = eventArgs.BasicProperties?.Headers?.ToDictionary(
                    kvp => kvp.Key,
                    kvp => kvp.Value) ?? new Dictionary<string, object>()
            };
        }

        private async Task HandleMessageFailure(BasicDeliverEventArgs eventArgs, ConsumerOptions options, string queueName, MessageContext context)
        {
            await Task.Run(() =>
            {
                var retryCount = GetRetryCount(eventArgs.BasicProperties);

                if (retryCount < options.MaxRetryAttempts)
                {
                    // Reject and requeue for retry
                    _channel.BasicNackAsync(eventArgs.DeliveryTag, multiple: false, requeue: true);
                    _logger.LogWarning("Message rejected and requeued for retry. Queue: '{QueueName}', Message ID: {MessageId}, Retry: {RetryCount}/{MaxRetries}",
                        queueName, context.MessageId, retryCount + 1, options.MaxRetryAttempts);
                }
                else
                {
                    // Send to dead letter queue or reject permanently
                    if (options.EnableDeadLetterQueue && !string.IsNullOrEmpty(options.DeadLetterQueue))
                    {
                        // Move to dead letter queue would require additional setup
                        _logger.LogError("Message moved to dead letter queue. Queue: '{QueueName}', Message ID: {MessageId}",
                            queueName, context.MessageId);
                    }

                    _channel.BasicNackAsync(eventArgs.DeliveryTag, multiple: false, requeue: false);
                    _logger.LogError("Message permanently rejected after {MaxRetries} attempts. Queue: '{QueueName}', Message ID: {MessageId}",
                        options.MaxRetryAttempts, queueName, context.MessageId);
                }
            });
        }

        private int GetRetryCount(IReadOnlyBasicProperties? properties)
        {
            if (properties?.Headers != null && properties.Headers.TryGetValue("x-retry-count", out var retryCountObj))
            {
                return retryCountObj switch
                {
                    int count => count,
                    byte[] bytes => BitConverter.ToInt32(bytes, 0),
                    _ => 0
                };
            }
            return 0;
        }

        public async void Dispose()
        {
            if (!_disposed)
            {
                try
                {
                    // Stop all consumers first
                    await StopAllConsumersAsync();

                    await _channel?.CloseAsync();
                    _channel?.Dispose();
                    await _connection?.CloseAsync();
                    _connection?.Dispose();

                    _logger.LogInformation("RabbitMQ connection disposed successfully");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error disposing RabbitMQ connection");
                }
                finally
                {
                    _disposed = true;
                }
            }
        }
    }

}
