namespace DistributedSystemsTemplatesAndDesigns.Models
{
    public class MessageContext
    {
        public string MessageId { get; set; } = string.Empty;
        public string? CorrelationId { get; set; }
        public string? ReplyTo { get; set; }
        public DateTimeOffset Timestamp { get; set; }
        public string ContentType { get; set; } = string.Empty;
        public string RoutingKey { get; set; } = string.Empty;
        public string Exchange { get; set; } = string.Empty;
        public ulong DeliveryTag { get; set; }
        public bool Redelivered { get; set; }
        public Dictionary<string, object> Headers { get; set; } = new();
    }
}
