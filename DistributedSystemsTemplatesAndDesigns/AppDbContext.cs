using DistributedSystemsTemplatesAndDesigns.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace DistributedSystemsTemplatesAndDesigns
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options) { }

        public DbSet<Product> Products => Set<Product>();
        public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Loop through all entities
            modelBuilder.Entity<OutboxMessage>(builder =>
            {
                builder.ToTable("outbox_messages");
                builder.Property(x => x.Id).HasColumnName("id");
                builder.Property(x => x.Type).HasColumnName("type");
                builder.Property(x => x.Content).HasColumnName("content");
                builder.Property(x => x.OccurredOnUtc).HasColumnName("occurred_on_utc");
                builder.Property(x => x.ProcessedOnUtc).HasColumnName("processed_on_utc");
                builder.Property(x => x.Error).HasColumnName("error");
            });


            modelBuilder.Entity<OutboxMessage>()
                 .ToTable("outbox_messages");

            modelBuilder.Entity<Product>()
                 .ToTable("products");
            modelBuilder.HasPostgresExtension("uuid-ossp");
        }
    }

}
