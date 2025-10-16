using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ForesightDomain.Models
{
    public class StoreAnalytics
    {
        public int TotalRecommendationImpressions { get; set; }
        public int UniqueCustomersShownRecommendations { get; set; }
        public int TotalClicks { get; set; }
        public int UniqueCustomersClicked { get; set; }
        public int TotalPurchases { get; set; }
        public int UniqueCustomersPurchased { get; set; }
        public double ClickThroughRate { get; set; }
        public double ConversionRate { get; set; }
        public Dictionary<DateTime, DailyMetrics> DailyMetrics { get; set; }
        public List<ProductPerformance> TopPerformingProducts { get; set; }
    }

    public class DailyMetrics
    {
        public int DailyImpressions { get; set; }
        public int DailyClicks { get; set; }
        public int DailyPurchases { get; set; }
        public int UniqueCustomers { get; set; }
        public double DailyClickThroughRate { get; set; }
        public double DailyConversionRate { get; set; }
    }

    public class ProductPerformance
    {
        public string ProductId { get; set; }
        public string ProductName { get; set; }
        public int TimesRecommended { get; set; }
        public int TimesClicked { get; set; }
        public int TimesPurchased { get; set; }
        public double ClickThroughRate { get; set; }
        public double ConversionRate { get; set; }
    }
}
