using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

//Student: Божидар Бисеров Досев | FN: f113085
namespace Project.Models
{
    // DTO for FMP batch quote
    public sealed class QuoteDto
    {
        public string symbol { get; set; } = "";
        public string name { get; set; } = "";
        public double price { get; set; }
        public double change { get; set; }
        public double changesPercentage { get; set; }
        public long volume { get; set; }
    }
}
