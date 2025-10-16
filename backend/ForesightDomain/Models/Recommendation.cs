namespace ForesightDomain.Models
{
    public class Recommendation
    {
        public Guid Id { get; set; }

        public Store Store { get; set; }

        public Customer Customer { get; set; }

        // These are the products offered to the customer, curiated by AI
        public ICollection<Product> RecommendedProducts { get; set; }

        // This is the product the customer interacted with
        public Product InteractedProduct { get; set; }

        public int ImpressionCount { get; set; }

        public DateTime LastImpressionDate { get; set; }

        public InteractionStatus InteractionStatus { get; set; }

        public RecommendationPlacement RecommendationLocation { get; set; } 
    }

    public enum InteractionStatus
    {
        Ignored,
        Liked,
        Clicked,
        AddedToCart,
        Purchased
    }

    public enum RecommendationPlacement
    {
        ProductPage,
        Checkout,
        AfterCheckout
    }
}
