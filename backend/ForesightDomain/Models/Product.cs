namespace ForesightDomain.Models
{
    public class Product
    {
        // want to keep this VERY light becaues database could get out of sync with Shopify
        // will not track inventory, pricing, etc as it could change without notice
        public Guid Id { get; set; }

        public Store Store { get; set; }

        public string Name { get; set; }
    }
}
