using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RiskEvaluator.Worker.Models
{
    public class RiskEvaluationRules
    {
        public decimal MaxIndividualAmount { get; set; } = 0;
        public decimal MaxDailyAmount { get; set; } = 0;
    }
}
