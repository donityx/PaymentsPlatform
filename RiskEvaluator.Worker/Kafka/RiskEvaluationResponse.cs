using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RiskEvaluator.Worker.Kafka
{
    public class RiskEvaluationResponse
    {
        public Guid ExternalOperationId { get; set; }
        public string Status { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
    }
}
