using DistributedSystemsTemplatesAndDesigns.Dtos;
using DistributedSystemsTemplatesAndDesigns.Models;
using DistributedSystemsTemplatesAndDesigns.Services.Contract;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using System.Xml.Linq;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;

namespace DistributedSystemsTemplatesAndDesigns.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProductController : ControllerBase
    {
        private readonly AppDbContext context;

        public ProductController(AppDbContext context)
        {
            this.context = context;
        }
        [HttpPost]
        public async Task<IActionResult> CreateProduct(CreateProductDto createProductDto)
        {
            var prodcut = new Product
            {
                Description = createProductDto.Description,
                Name = createProductDto.Name,
                Price = createProductDto.Price,
            };
            await InsertProduct(prodcut);
            return Ok(prodcut);
        }

        private async Task InsertProduct(Product product)
        {
            await using var transaction = await context.Database.BeginTransactionAsync();
            try
            {
                await context.Products.AddAsync(product);

                var outboxMessage = new OutboxMessage
                {
                    Id = Guid.NewGuid(),
                    OccurredOnUtc = DateTime.UtcNow,
                    Type = typeof(Product).FullName, // We'll need this for deserialization
                    Content = JsonSerializer.Serialize(product),
                };
                await context.OutboxMessages.AddAsync(outboxMessage);
                await context.SaveChangesAsync();
                await transaction.CommitAsync();

            }
            catch (Exception ex)
            {
                // Rollback on any failure
                await transaction.RollbackAsync();
                throw;
            }

        }
    }

}
