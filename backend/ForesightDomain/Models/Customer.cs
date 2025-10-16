namespace ForesightDomain.Models
{
    public class Customer
    {
        public Guid Id { get; set; }

        public Store Store { get; set; }

        public string ShopifyCustomerId { get; set; }

        public ICollection<Order> Orders { get; set; }
    }
}
