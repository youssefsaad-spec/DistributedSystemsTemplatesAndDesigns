using DistributedSystemsTemplatesAndDesigns;
using DistributedSystemsTemplatesAndDesigns.Models;
using DistributedSystemsTemplatesAndDesigns.Services.Contract;
using DistributedSystemsTemplatesAndDesigns.Services.Implementation;
using DistributedSystemsTemplatesAndDesigns.Worker;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Npgsql;
using Quartz;
using System;
using System.Reflection;

var builder = WebApplication.CreateBuilder(args);


// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

//builder.Services.AddScoped<IOutboxRepository, OutboxRepository>();

// Npgsql for Dapper / OutboxWorker
builder.Services.AddSingleton<NpgsqlDataSource>(sp =>
{
    var cs = sp.GetRequiredService<IConfiguration>()
               .GetConnectionString("Default");
    return NpgsqlDataSource.Create(cs);
});
builder.Services.AddSingleton<Assembly>(
    typeof(Program).Assembly   // or typeof(ProductCreated).Assembly
);


// RabbitMQ config binding
builder.Services.Configure<RabbitMQConfiguration>(
    builder.Configuration.GetSection("RabbitMQ"));

builder.Services.AddSingleton(sp =>
    sp.GetRequiredService<IOptions<RabbitMQConfiguration>>().Value);

// RabbitMQ client
builder.Services.AddSingleton<IRabbitMQService, RabbitMQService>();
// Add Quartz services
builder.Services.AddQuartz(q =>
{
    q.UseMicrosoftDependencyInjectionJobFactory();

    // Define the job
    var jobKey = new JobKey("OutboxWorker");
    q.AddJob<OutboxWorker>(opts => opts.WithIdentity(jobKey));

    // Create a trigger: run every 10 seconds
    q.AddTrigger(opts => opts
        .ForJob(jobKey)
        .WithIdentity("OutboxWorker-trigger")
        .WithSimpleSchedule(x => x
            .WithInterval(TimeSpan.FromSeconds(10))
            .RepeatForever()));
});
builder.Services.AddQuartzHostedService(q => q.WaitForJobsToComplete = true);


var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
