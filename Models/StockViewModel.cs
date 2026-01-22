using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

//Student: Божидар Бисеров Досев | FN: f113085
namespace Project.Models
{
    // Merged model for UI (grid)
    public sealed class StockViewModel
    {
        public int Rank { get; set; }
        public string Symbol { get; set; } = "";
        public string Name { get; set; } = "";
        public double Price { get; set; }
        public double ChangePercent { get; set; }
        public double MarketCap { get; set; }
    }
}
