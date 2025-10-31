using Microsoft.EntityFrameworkCore;
using RiskEvaluator.Worker;
using RiskEvaluator.Worker.Data;
using RiskEvaluator.Worker.Models;
using RiskEvaluator.Worker.Services;


var builder = Host.CreateApplicationBuilder(args);
// Configuración de SQL Server
builder.Services.AddDbContext<PaymentsDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.Configure<RiskEvaluationRules>(
    builder.Configuration.GetSection("RiskEvaluation"));

// Registrar servicios
builder.Services.AddSingleton<RiskEvaluationService>();
builder.Services.AddHostedService<Worker>();


var host = builder.Build();
// Esperar a que SQL Server esté disponible
using (var scope = host.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    var dbContext = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();

    var retryCount = 0;
    const int maxRetries = 10;

    while (retryCount < maxRetries)
    {
        try
        {
            await dbContext.Database.CanConnectAsync();
            logger.LogInformation("Successfully connected to database");
            break;
        }
        catch (Exception ex)
        {
            retryCount++;
            logger.LogWarning(ex, "Attempt {RetryCount}/{MaxRetries} - Waiting for database...", retryCount, maxRetries);
            await Task.Delay(5000);
        }
    }
}
host.Run();
