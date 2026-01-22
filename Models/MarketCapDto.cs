using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

//Student: Божидар Бисеров Досев | FN: f113085
namespace Project.Models
{
    // DTO for FMP market cap
    public sealed class MarketCapDto
    {
        public string symbol { get; set; } = "";
        public double marketCap { get; set; }
    }
}
