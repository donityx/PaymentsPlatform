namespace Payments.API.Models
{
    public class PaymentResponse
    {
        public Guid ExternalOperationId { get; set; }
        public Guid CustomerId { get; set; }
        public decimal Amount { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}
