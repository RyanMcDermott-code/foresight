using ForesightDAL.DBContexts;
using ForesightServices.Helpers;
using ShopifySharp.Filters;
using ShopifySharp;
using System.Globalization;
using Microsoft.Extensions.Logging;
using ForesightDomain.Models;
using CsvHelper;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace ForesightServices.Services
{
    public class DataCollectionService : IDataCollectionService
    {
        private readonly AppDbContext _context;
        private readonly ILogger<DataCollectionService> _logger;

        public DataCollectionService(AppDbContext context, ILogger<DataCollectionService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<bool> TrackRecommendationInteractionAsync(
            string shopifyDomain,
            string customerId,
            string productId,
            InteractionStatus status,
            RecommendationPlacement placement,
            List<string> recommendedProductIds)
        {
            try
            {
                var store = await _context.Stores
                    .FirstOrDefaultAsync(s => s.ShopifyDomain == shopifyDomain);
                if (store == null) return false;

                var customer = await _context.Customers
                    .FirstOrDefaultAsync(c => c.ShopifyCustomerId == customerId && c.Store.Id == store.Id);
                if (customer == null) return false;

                var interactedProduct = await _context.Products
                    .FirstOrDefaultAsync(p => p.Id.ToString() == productId && p.Store.Id == store.Id);
                if (interactedProduct == null) return false;

                var recommendedProducts = await _context.Products
                    .Where(p => recommendedProductIds.Contains(p.Id.ToString()) && p.Store.Id == store.Id)
                    .ToListAsync();

                var existing = await _context.RecommendationInteractions
                    .Include(r => r.RecommendedProducts)
                    .FirstOrDefaultAsync(r =>
                        r.Customer.Id == customer.Id &&
                        r.InteractedProduct.Id == interactedProduct.Id &&
                        r.Store.Id == store.Id);

                if (existing != null)
                {
                    if (status == InteractionStatus.Ignored) 
                    {
                        existing.ImpressionCount++;
                        existing.LastImpressionDate = DateTime.UtcNow;
                    }
                    else
                    {
                        existing.InteractionStatus = status;
                    }
                    _context.Update(existing);
                }
                else
                {
                    var recommendation = new Recommendation
                    {
                        Id = Guid.NewGuid(),
                        Store = store,
                        Customer = customer,
                        InteractedProduct = interactedProduct,
                        RecommendedProducts = recommendedProducts,
                        ImpressionCount = 1,
                        LastImpressionDate = DateTime.UtcNow,
                        InteractionStatus = status,
                        RecommendationLocation = placement
                    };
                    await _context.RecommendationInteractions.AddAsync(recommendation);
                }

                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error tracking recommendation interaction");
                return false;
            }
        }

        public async Task<IEnumerable<Recommendation>> GetInteractionsAsync(
            string shopifyDomain, DateTime startDate, DateTime endDate)
        {
            return await _context.RecommendationInteractions
                .Include(r => r.Store)
                .Include(r => r.Customer)
                .Include(r => r.InteractedProduct)
                .Include(r => r.RecommendedProducts)
                .Where(r => r.Store.ShopifyDomain == shopifyDomain &&
                       r.LastImpressionDate >= startDate &&
                       r.LastImpressionDate <= endDate)
                .ToListAsync();
        }
    }
}

