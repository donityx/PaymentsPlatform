using Payments.API.Data;
using Payments.API.Kafka;
using Payments.API.Models;
using Microsoft.EntityFrameworkCore;

namespace Payments.API.Services
{
    public class PaymentService
    {
        private readonly PaymentsDbContext _dbContext;
        private readonly IKafkaProducerService _kafkaProducer;
        private readonly ILogger<PaymentService> _logger;

        public PaymentService(PaymentsDbContext dbContext, IKafkaProducerService kafkaProducer, ILogger<PaymentService> logger)
        {
            _dbContext = dbContext;
            _kafkaProducer = kafkaProducer;
            _logger = logger;
        }
        public async Task<PaymentResponse> CreatePaymentAsync(CreatePaymentRequest request)
        {
            if (request.Amount <= 0)
            {
                throw new ArgumentException("La cantidad debe ser mayor que 0");
            }

            var payment = new Payment
            {
                ExternalOperationId = Guid.NewGuid(),
                CustomerId = request.CustomerId,
                ServiceProviderId = request.ServiceProviderId,
                PaymentMethodId = request.PaymentMethodId,
                Amount = request.Amount,
                Status = "evaluating",
                CreatedAt = DateTime.UtcNow
            };

            _dbContext.Payments.Add(payment);
            await _dbContext.SaveChangesAsync();

            _logger.LogInformation(
                "Se ha creado un pago con ExternalOperationId: {OperationId} para el cliente {CustomerId}",
                payment.ExternalOperationId,
                payment.CustomerId);

            var riskRequest = new RiskEvaluationRequest
            {
                ExternalOperationId = payment.ExternalOperationId,
                CustomerId = payment.CustomerId,
                Amount = payment.Amount
            };

            await _kafkaProducer.PublishRiskEvaluationRequestAsync(riskRequest);

            return MapToResponse(payment);
        }

        public async Task<PaymentResponse?> GetPaymentByOperationIdAsync(Guid externalOperationId)
        {
            var payment = await _dbContext.Payments
                .FirstOrDefaultAsync(p => p.ExternalOperationId == externalOperationId);

            return payment != null ? MapToResponse(payment) : null;
        }

        private static PaymentResponse MapToResponse(Payment payment)
        {
            return new PaymentResponse
            {
                ExternalOperationId = payment.ExternalOperationId,
                CustomerId = payment.CustomerId,
                Amount = payment.Amount,
                Status = payment.Status,
                CreatedAt = payment.CreatedAt,
                UpdatedAt = payment.UpdatedAt
            };
        }
    }
}
