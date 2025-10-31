using Microsoft.EntityFrameworkCore;
using Payments.API.Data;
using Payments.API.Kafka;
using Payments.API.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<PaymentsDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Configuración de Kafka
builder.Services.AddSingleton<IKafkaProducerService, KafkaProducerService>();
builder.Services.AddHostedService<RiskResponseConsumerService>();

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddScoped(typeof(PaymentService));

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new()
    {
        Title = "Payments API",
        Version = "v1",
        Description = "API para gestión de transferencias y pagos con evaluación de riesgo"
    });
});
//builder.Services.AddSingleton<IKafkaProducerService, KafkaProducerService>();
//builder.Services.AddHostedService<RiskResponseConsumerService>();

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
