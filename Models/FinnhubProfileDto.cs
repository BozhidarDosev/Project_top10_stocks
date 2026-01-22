using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

//Student: Божидар Бисеров Досев | FN: f113085
namespace Project.Models
{
    // Finnhub /stock/profile2 response (includes market cap)
    public sealed class FinnhubProfileDto
    {
        public string ticker { get; set; }
        public string name { get; set; }
        public double marketCapitalization { get; set; }
    }
}
