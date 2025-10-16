using ForesightDomain.Models;
using Microsoft.EntityFrameworkCore;

namespace ForesightDAL.DBContexts
{
    public interface IAppDbContext
    {
        public DbSet<Store> Stores { get; set; }

        public DbSet<Customer> Customers { get; set; }

        public DbSet<Order> Orders { get; set; }

        public DbSet<Product> Products { get; set; }

        public DbSet<Recommendation> RecommendationInteractions { get; set; }
    }
}
