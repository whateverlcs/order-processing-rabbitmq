using Microsoft.EntityFrameworkCore;
using OrderProcessing.Domain.Interfaces;
using OrderProcessing.Infrastructure.Data;
using OrderProcessing.Infrastructure.Repositories;
using OrderProcessing.Infrastructure.Services;
using OrderProcessing.Worker.Services;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IOrderProcessingService, OrderProcessingService>();
builder.Services.AddHostedService<OrderProcessorWorker>();

var host = builder.Build();
host.Run();