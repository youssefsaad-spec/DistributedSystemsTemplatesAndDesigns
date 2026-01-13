
using Dapper;
using DistributedSystemsTemplatesAndDesigns.Models;
using DistributedSystemsTemplatesAndDesigns.Services.Contract;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Polly;
using Quartz;
using System.Reflection;
using System.Text.Json;

namespace DistributedSystemsTemplatesAndDesigns.Worker
{
    public class OutboxWorker : IJob


    {
        private readonly NpgsqlDataSource dataSource;
        private readonly Assembly assembly;
        private readonly IRabbitMQService rabbitMQService;
        private readonly AppDbContext _context;

        public OutboxWorker( Assembly assembly , IRabbitMQService rabbitMQService,AppDbContext context)
        {


            this.assembly = assembly;
            this.rabbitMQService = rabbitMQService;
            this._context = context;
        }

        public async Task Execute(IJobExecutionContext context)
        {
            // Read unprocessed messages
            var messages = await _context.OutboxMessages
                .Where(m => m.ProcessedOnUtc == null)
                .OrderBy(m => m.OccurredOnUtc)
                .Take(100)
                .ToListAsync();

            foreach (var message in messages)
            {
                try
                {
                    // Deserialize message
                    var messageType = assembly.GetType(message.Type);
                    var deserializedMessage = JsonSerializer.Deserialize(message.Content, messageType);

                    // Send to RabbitMQ
                    await rabbitMQService.SendMessageAsync("product", "product_created", deserializedMessage);

                    // Mark as processed
                    message.ProcessedOnUtc = DateTime.UtcNow;
                    _context.OutboxMessages.Update(message);

                    await _context.SaveChangesAsync(); // EF handles transaction internally
                }
                catch (Exception ex)
                {
                    // Log error in the same row
                    message.ProcessedOnUtc = DateTime.UtcNow;
                    message.Error = ex.ToString();
                    _context.OutboxMessages.Update(message);

                    await _context.SaveChangesAsync();
                }
            }
        }



    }
}
