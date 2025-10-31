using Confluent.Kafka;
using Microsoft.EntityFrameworkCore;
using Payments.API.Data;
using System.Text.Json;

namespace Payments.API.Kafka
{
    public class RiskResponseConsumerService : BackgroundService
    {
        private readonly ILogger<RiskResponseConsumerService> _logger;
        private readonly IServiceProvider _serviceProvider;
        private readonly IConfiguration _configuration;
        private IConsumer<string, string>? _consumer;

        public RiskResponseConsumerService(ILogger<RiskResponseConsumerService> logger, IServiceProvider serviceProvider, IConfiguration configuration)
        {
            _logger = logger;
            _serviceProvider = serviceProvider;
            _configuration = configuration;
        }
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await Task.Delay(5000, stoppingToken);
            var config = new ConsumerConfig
            {
                BootstrapServers = _configuration["Kafka:BootstrapServers"],
                GroupId = "payments-api-consumer-group",
                AutoOffsetReset = AutoOffsetReset.Earliest,
                EnableAutoCommit = false
            };

            _consumer = new ConsumerBuilder<string, string>(config).Build();
            var topic = _configuration["Kafka:Topics:RiskEvaluationResponse"] ?? "risk-evaluation-response";
            _consumer.Subscribe(topic);

            _logger.LogInformation("El consumidor comenzó a escuchar la respuesta al topic: {Topic}", topic);

            try
            {
                while (!stoppingToken.IsCancellationRequested)
                {
                    try
                    {
                        var consumeResult = _consumer.Consume(stoppingToken);

                        if (consumeResult?.Message?.Value != null)
                        {
                            await ProcessResponseAsync(consumeResult.Message.Value, stoppingToken);
                            _consumer.Commit(consumeResult);
                        }
                    }
                    catch (ConsumeException ex)
                    {
                        _logger.LogError(ex, "Error al consumir mensajes de Kafka");
                    }
                }
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("El consumidor de respuesta al riesgo está cerrando");
            }
            finally
            {
                _consumer?.Close();
            }
        }

        private async Task ProcessResponseAsync(string messageValue, CancellationToken cancellationToken)
        {
            try
            {
                var response = JsonSerializer.Deserialize<RiskEvaluationResponse>(messageValue);

                if (response == null)
                {
                    _logger.LogWarning("No se recibió respuesta de la evaluación de riesgos.");
                    return;
                }

                using var scope = _serviceProvider.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();

                var payment = await dbContext.Payments
                    .FirstOrDefaultAsync(p => p.ExternalOperationId == response.ExternalOperationId, cancellationToken);

                if (payment != null)
                {
                    payment.Status = response.Status;
                    payment.UpdatedAt = DateTime.UtcNow;
                    await dbContext.SaveChangesAsync(cancellationToken);

                    _logger.LogInformation("Pago actualizado  {OperationId} con estado  {Status}. Motivo: {Reason}",
                        response.ExternalOperationId,
                        response.Status,
                        response.Reason
                    );
                }
                else
                {
                    _logger.LogWarning("No se ha encontrado el pago para la operación {OperationId}", response.ExternalOperationId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al procesar los riesgos");
            }
        }

        public override void Dispose()
        {
            _consumer?.Dispose();
            base.Dispose();
        }
    }
}
