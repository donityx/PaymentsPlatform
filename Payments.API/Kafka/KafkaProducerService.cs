using Confluent.Kafka;
using System.Text.Json;

namespace Payments.API.Kafka
{
    public class KafkaProducerService : IKafkaProducerService, IDisposable
    {
        private readonly IProducer<string, string> _producer;
        private readonly string _topic;
        private readonly ILogger<KafkaProducerService> _logger;

        public KafkaProducerService(IConfiguration configuration, ILogger<KafkaProducerService> logger)
        {
            _logger = logger;
            var config = new ProducerConfig
            {
                BootstrapServers = configuration["Kafka:BootstrapServers"],
                ClientId = "payments-api-producer"
            };

            _producer = new ProducerBuilder<string, string>(config).Build();
            _topic = configuration["Kafka:Topics:RiskEvaluationRequest"] ?? "risk-evaluation-request";
        }

        public async Task PublishRiskEvaluationRequestAsync(RiskEvaluationRequest request)
        {
            try
            {
                var message = new Message<string, string>
                {
                    Key = request.ExternalOperationId.ToString(),
                    Value = JsonSerializer.Serialize(request)
                };

                var result = await _producer.ProduceAsync(_topic, message);

                _logger.LogInformation(
                    "Solicitud de evaluación de riesgos publicada para la operación {OperationId} en el topic {Topic}",
                    request.ExternalOperationId,
                    _topic
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al publicar la solicitud de evaluación de riesgos para la operación  {OperationId}",
                    request.ExternalOperationId);
                throw;
            }
        }

        public void Dispose()
        {
            _producer?.Flush(TimeSpan.FromSeconds(10));
            _producer?.Dispose();
        }
    }
}
