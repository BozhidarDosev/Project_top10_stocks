using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

//Student: Божидар Бисеров Досев | FN: f113085
namespace Project.Models
{
    // Finnhub /quote response (c, d, dp, etc.)
    public sealed class FinnhubQuoteDto
    {
        public double c { get; set; }   // current price
        public double d { get; set; }   // change
        public double dp { get; set; }  // percent change
        public double h { get; set; }
        public double l { get; set; }
        public double o { get; set; }
        public double pc { get; set; }
        public long t { get; set; }
    }
}
