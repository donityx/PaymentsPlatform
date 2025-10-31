namespace Payments.API.Kafka
{
    public class RiskEvaluationRequest
    {
        public Guid ExternalOperationId { get; set; }
        public Guid CustomerId { get; set; }
        public decimal Amount { get; set; }
    }
}
