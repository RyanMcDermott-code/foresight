namespace ForesightDomain.Models
{
    public class GetRecommendationRequest
    {
        public string ShopName { get; set; }

        public string ProductId { get; set; }

        public int NumberOfRecommendations { get; set; } = 10;
    }
}
