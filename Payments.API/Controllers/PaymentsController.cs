using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Payments.API.Data;
using Payments.API.Kafka;
using Payments.API.Models;
using Payments.API.Services;

namespace Payments.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PaymentsController : ControllerBase // Controller
    {
        private readonly ILogger<PaymentsController> _logger;
        private readonly PaymentService _paymentService;

        public PaymentsController(PaymentService paymentService, ILogger<PaymentsController> logger)
        {
            _logger = logger;
            _paymentService = paymentService;
        }

        [HttpPost]
        [ProducesResponseType(typeof(PaymentResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> CreatePayment([FromBody] CreatePaymentRequest request)
        {
            try
            {
                var response = await _paymentService.CreatePaymentAsync(request);

                return CreatedAtAction(
                    nameof(GetPayment),
                    new { externalOperationId = response.ExternalOperationId },
                    response);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al crear el Pago");
                return StatusCode(500, new { error = "Error Interno" });
            }
        }

        [HttpGet("{externalOperationId:guid}")]
        [ProducesResponseType(typeof(PaymentResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetPayment(Guid externalOperationId)
        {
            try
            {
                var payment = await _paymentService.GetPaymentByOperationIdAsync(externalOperationId);

                if (payment == null)
                {
                    return NotFound(new { error = $"No se encontro el pago con ExternalOperationId {externalOperationId}" });
                }

                return Ok(payment);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al recuperar el pago {OperationId}", externalOperationId);
                return StatusCode(500, new { error = "Error interno" });
            }
        }
    }
}
