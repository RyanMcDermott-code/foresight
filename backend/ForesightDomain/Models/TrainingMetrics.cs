using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ForesightDomain.Models
{
    public class TrainingMetrics
    {
        public int Epoch { get; set; }
        public double Loss { get; set; }
        public double PurchaseOutputLoss { get; set; }
        public double LikeOutputLoss { get; set; }
        public double PurchaseOutputAccuracy { get; set; }
        public double LikeOutputAccuracy { get; set; }
        public double ValidationLoss { get; set; }
        public double ValidationPurchaseOutputLoss { get; set; }
        public double ValidationLikeOutputLoss { get; set; }
        public double ValidationPurchaseOutputAccuracy { get; set; }
        public double ValidationLikeOutputAccuracy { get; set; }
    }

    public class TrainingResults
    {
        public List<TrainingMetrics> EpochMetrics { get; set; }
        public TestMetrics FinalTestMetrics { get; set; }
    }

    public class TestMetrics
    {
        public double TestLoss { get; set; }
        public double PurchaseLoss { get; set; }
        public double PurchaseAccuracy { get; set; }
        public double LikeLoss { get; set; }
        public double LikeAccuracy { get; set; }
    }
}
