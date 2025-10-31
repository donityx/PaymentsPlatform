namespace Payments.API.Kafka
{
    public class RiskEvaluationResponse
    {
        public Guid ExternalOperationId { get; set; }
        public string Status { get; set; } = string.Empty; 
        public string Reason { get; set; } = string.Empty;
    }
}
