namespace ForesightDomain.Models
{
    public class Order
    {
        public Guid Id { get; set; }

        public Store Store { get; set; }

        public Customer Customer { get; set; }

        public DateTime PurchaseDate { get; set; }

        public ICollection<OrderItem> Items { get; set; }
    }
}
  