namespace ForesightDomain.Models
{
    public class Store
    {
        public Guid Id { get; set; }

        public string Name { get; set; }

        public string ShopifyDomain { get; set; }

        public string ShopifyAccessToken { get; set; }

        public ICollection<Customer> Customers { get; set; }

        public ICollection<Product> Products { get; set; }

        public ICollection<Order> Orders { get; set; }


        // Analytics
        public ICollection<Recommendation> RecommendationInteractions { get; set; }
    }
}
