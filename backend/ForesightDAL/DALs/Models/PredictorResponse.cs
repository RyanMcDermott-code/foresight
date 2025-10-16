namespace ForesightDAL.DALs.Models
{
    public class PredictorResponse
    {
        public string Rank { get; set; }

        public string ProductId { get; set; }

        public long PurchaseProb {  get; set; }

        public long LikeProb { get; set; }
    }
}
