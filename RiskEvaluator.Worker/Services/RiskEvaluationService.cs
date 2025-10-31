using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using RiskEvaluator.Worker.Data;
using System.Collections.Concurrent;
using Microsoft.Extensions.Options;
using RiskEvaluator.Worker.Models;

namespace RiskEvaluator.Worker.Services
{
    public class RiskEvaluationService
    {
        private readonly ILogger<RiskEvaluationService> _logger;
        private readonly IServiceProvider _serviceProvider;
        private readonly ConcurrentDictionary<string, decimal> _dailyAccumulated;
        private readonly RiskEvaluationRules _rules;

        public RiskEvaluationService(ILogger<RiskEvaluationService> logger, IServiceProvider serviceProvider, IOptions<RiskEvaluationRules> rules)
        {
            _logger = logger;
            _serviceProvider = serviceProvider;
            _dailyAccumulated = new ConcurrentDictionary<string, decimal>();
            _rules = rules.Value;
        }
        public async Task<(string Status, string Reason)> EvaluateRiskAsync(Guid customerId, decimal amount)
        {
            if (amount > _rules.MaxIndividualAmount)
            {
                _logger.LogWarning("Pago denegado para el cliente  {CustomerId}: el importe {Amount} supera el límite de 2000",
                    customerId,
                    amount
                );
                return ("denied", "El importe supera el límite de transacción individual de  2000");
            }

            // Regla 2: Acumulado diario > 5000
            var today = DateTime.UtcNow.Date;
            var dailyKey = $"{customerId}_{today:yyyyMMdd}";

            // Obtener acumulado desde la base de datos
            var dailyTotal = await GetDailyTotalFromDatabaseAsync(customerId, today);
            _dailyAccumulated[dailyKey] = dailyTotal;

            var newTotal = dailyTotal + amount;

            if (newTotal > _rules.MaxDailyAmount)
            {
                _logger.LogWarning("Pago denegado para el cliente {CustomerId}: el total diario {Total} excedería el límite de 5000", customerId, newTotal);
                return ("denied", $"cantidad acumulada diariamente ({newTotal:F2}) excedería el límite de 5000");
            }
            _dailyAccumulated[dailyKey] = newTotal;

            _logger.LogInformation("Pago aceptado para el cliente  {CustomerId}: importe {Amount}, total diario: {Total}", customerId, amount, newTotal );

            return ("accepted", $"Pago aprobado. Total diario: {newTotal:F2}");
        }

        private async Task<decimal> GetDailyTotalFromDatabaseAsync(Guid customerId, DateTime date)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();

                var startOfDay = date.Date;
                var endOfDay = startOfDay.AddDays(1);

                var total = await dbContext.Payments
                    .Where(p => p.CustomerId == customerId
                             && p.CreatedAt >= startOfDay
                             && p.CreatedAt < endOfDay
                             && p.Status == "accepted")
                    .SumAsync(p => (decimal?)p.Amount) ?? 0;

                return total;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener el total diario de la base de datos para el cliente {CustomerId}", customerId);
                return 0;
            }
        }

        public void ClearOldCache()
        {
            var today = DateTime.UtcNow.Date.ToString("yyyyMMdd");
            var keysToRemove = _dailyAccumulated.Keys
                .Where(k => !k.EndsWith(today))
                .ToList();

            foreach (var key in keysToRemove)
            {
                _dailyAccumulated.TryRemove(key, out _);
            }

            if (keysToRemove.Any())
            {
                _logger.LogInformation("Se borraron {Count} entradas antiguas de la caché", keysToRemove.Count);
            }
        }
    }
}
