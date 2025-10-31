using Confluent.Kafka;
using RiskEvaluator.Worker.Services;
using System.Text.Json;
using RiskEvaluator.Worker.Kafka;


namespace RiskEvaluator.Worker
{
    public class Worker : BackgroundService
    {
        private readonly ILogger<Worker> _logger;
        private readonly IConfiguration _configuration;
        private readonly RiskEvaluationService _riskService;
        private IConsumer<string, string>? _consumer;
        private IProducer<string, string>? _producer;

        public Worker(ILogger<Worker> logger, IConfiguration configuration, RiskEvaluationService riskService)
        {
            _logger = logger;
            _configuration = configuration;
            _riskService = riskService;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // Configurar Kafka Consumer
            var consumerConfig = new ConsumerConfig
            {
                BootstrapServers = _configuration["Kafka:BootstrapServers"],
                GroupId = "risk-evaluator-group",
                AutoOffsetReset = AutoOffsetReset.Earliest,
                EnableAutoCommit = false
            };

            _consumer = new ConsumerBuilder<string, string>(consumerConfig).Build();
            var requestTopic = _configuration["Kafka:Topics:RiskEvaluationRequest"] ?? "risk-evaluation-request";
            _consumer.Subscribe(requestTopic);

            // Configurar Kafka Producer
            var producerConfig = new ProducerConfig
            {
                BootstrapServers = _configuration["Kafka:BootstrapServers"],
                ClientId = "risk-evaluator-producer"
            };

            _producer = new ProducerBuilder<string, string>(producerConfig).Build();

            _logger.LogInformation("El proceso de evaluación de riesgos se ha iniciado, escuchando el topic: {Topic}", requestTopic);

            // Timer para limpiar caché antiguo cada hora
            using var timer = new PeriodicTimer(TimeSpan.FromHours(1));

            var cleanupTask = Task.Run(async () =>
            {
                while (!stoppingToken.IsCancellationRequested)
                {
                    await timer.WaitForNextTickAsync(stoppingToken);
                    _riskService.ClearOldCache();
                }
            }, stoppingToken);

            try
            {
                while (!stoppingToken.IsCancellationRequested)
                {
                    try
                    {
                        var consumeResult = _consumer.Consume(stoppingToken);

                        if (consumeResult?.Message?.Value != null)
                        {
                            await ProcessRequestAsync(consumeResult.Message.Value, stoppingToken);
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
                _logger.LogInformation("El trabajador evaluador de riesgos está cerrando");
            }
            finally
            {
                _consumer?.Close();
                _producer?.Flush(TimeSpan.FromSeconds(10));
            }
        }
        private async Task ProcessRequestAsync(string messageValue, CancellationToken cancellationToken)
        {
            try
            {
                var request = JsonSerializer.Deserialize<RiskEvaluationRequest>(messageValue);

                if (request == null)
                {
                    _logger.LogWarning("Solicitud nula recibida");
                    return;
                }

                _logger.LogInformation(
                    "Procesando la evaluación de riesgos para la operación  {OperationId}, cliente {CustomerId}, imorte {Amount}",
                    request.ExternalOperationId,
                    request.CustomerId,
                    request.Amount
                );

               
                var (status, reason) = await _riskService.EvaluateRiskAsync(
                    request.CustomerId,
                    request.Amount
                );

                
                var response = new RiskEvaluationResponse
                {
                    ExternalOperationId = request.ExternalOperationId,
                    Status = status,
                    Reason = reason
                };

                
                await PublishResponseAsync(response, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al procesar la solicitud de evaluación de riesgos");
            }
        }

        private async Task PublishResponseAsync(RiskEvaluationResponse response, CancellationToken cancellationToken)
        {
            try
            {
                var responseTopic = _configuration["Kafka:Topics:RiskEvaluationResponse"] ?? "risk-evaluation-response";

                var message = new Message<string, string>
                {
                    Key = response.ExternalOperationId.ToString(),
                    Value = JsonSerializer.Serialize(response)
                };

                var result = await _producer!.ProduceAsync(responseTopic, message, cancellationToken);

                _logger.LogInformation(
                    "Respuesta publicada a la evaluación de riesgos para la operación  {OperationId} con estado {Status}",
                    response.ExternalOperationId,
                    response.Status
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en la evalucioan de riesgos");
                throw;
            }
        }

        public override void Dispose()
        {
            _consumer?.Dispose();
            _producer?.Dispose();
            base.Dispose();
        }

    }
}
