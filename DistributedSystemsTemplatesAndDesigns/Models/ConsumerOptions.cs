namespace DistributedSystemsTemplatesAndDesigns.Models
{
    public class ConsumerOptions
    {
        public bool AutoAck { get; set; } = false;
        public ushort PrefetchCount { get; set; } = 10;
        public string ConsumerTag { get; set; } = string.Empty;
        public bool Exclusive { get; set; } = false;
        public int MaxRetryAttempts { get; set; } = 3;
        public TimeSpan RetryDelay { get; set; } = TimeSpan.FromSeconds(5);
        public bool EnableDeadLetterQueue { get; set; } = true;
        public string? DeadLetterExchange { get; set; }
        public string? DeadLetterQueue { get; set; }
    }
}
