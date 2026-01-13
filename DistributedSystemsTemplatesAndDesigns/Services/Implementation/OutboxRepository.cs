//using Dapper;
//using DistributedSystemsTemplatesAndDesigns.Models;
//using DistributedSystemsTemplatesAndDesigns.Services.Contract;
//using Npgsql;
//using System.Text.Json;

//namespace DistributedSystemsTemplatesAndDesigns.Services.Implementation
//{
//    public class OutboxRepository : IOutboxRepository
//    {
//        //private readonly NpgsqlDataSource dataSource;

//        //public OutboxRepository(NpgsqlDataSource dataSource)
//        //{
//        //    this.dataSource = dataSource;
//        //}
//        public async Task AddToOutbox<T>(T message, dataSource _context)
//        {
//            var outboxMessage = new OutboxMessage
//            {
//                Id = Guid.NewGuid(),
//                OccurredOnUtc = DateTime.UtcNow,
//                Type = typeof(T).FullName, // We'll need this for deserialization
//                Content = JsonSerializer.Serialize(message),
                
//            };

            
//            await using var connection = await dataSource.OpenConnectionAsync();
//            await connection.ExecuteAsync(
//                @"""
//                   INSERT INTO outbox_messages (id, occurred_on_utc, type, content)
//                   VALUES (@Id, @OccurredOnUtc, @Type, @Content::jsonb)
//                   """,
//                outboxMessage);
//        }
//    }
//}
