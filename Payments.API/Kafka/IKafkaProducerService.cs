using Confluent.Kafka;
using System.Text.Json;

namespace Payments.API.Kafka
{
    public interface IKafkaProducerService
    {
        Task PublishRiskEvaluationRequestAsync(RiskEvaluationRequest request);
    }
}
