using ForesightDAL.DBContexts;
using ForesightDomain.Models;
using Microsoft.EntityFrameworkCore;
using ForesightServices.Helpers;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;

namespace ForesightServices.Services
{
    public class StoreService : IStoreService
    {
        private readonly AppDbContext _appDbContext;
        private readonly IShopifyService _shopifyService;
        private readonly ILogger<StoreService> _logger;

        public StoreService(
            AppDbContext appDbContext,
            IShopifyService shopifyService,
            ILogger<StoreService> logger,
            IConfiguration configuration)
        {
            _appDbContext = appDbContext;
            _shopifyService = shopifyService;
            _logger = logger;
        }

        public async Task<TrainingResults> GetTrainingMetrics(string shopifyDomain, string environmentBasePath)
        {
            try
            {
                _logger.LogInformation("Retrieving training metrics for store: {ShopifyDomain}", shopifyDomain);

                var logPath = Path.Combine(
                    environmentBasePath,
                    "TensorflowModels",
                    shopifyDomain,
                    $"{shopifyDomain}_traininglog.txt"
                );

                _logger.LogInformation("Looking for training log at path: {LogPath}", logPath);

                if (!File.Exists(logPath))
                {
                    _logger.LogWarning("Training log not found at path: {LogPath}", logPath);
                    throw new FileNotFoundException($"Training log not found for store {shopifyDomain}");
                }

                var logContent = await File.ReadAllTextAsync(logPath);
                var results = new TrainingResults
                {
                    EpochMetrics = new List<TrainingMetrics>()
                };

                var lines = logContent.Split('\n');
                var currentEpoch = 0;

                foreach (var line in lines)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;

                    if (line.StartsWith("Epoch"))
                    {
                        currentEpoch = int.Parse(line.Split('/')[0].Split(' ')[1]);
                        continue;
                    }

                    if (line.Contains("[==============================]"))
                    {
                        var metrics = ParseNewMetricsFormat(line, currentEpoch);
                        if (metrics != null)
                        {
                            results.EpochMetrics.Add(metrics);
                        }
                    }
                }

                _logger.LogInformation("Successfully parsed training metrics for store: {ShopifyDomain}", shopifyDomain);
                return results;
            }
            catch (Exception ex) when (ex is not FileNotFoundException)
            {
                _logger.LogError(ex, "Error parsing training metrics for store: {ShopifyDomain}", shopifyDomain);
                throw;
            }
        }

        private TrainingMetrics ParseNewMetricsFormat(string line, int epoch)
        {
            try
            {
                // Example line format:
                // 4/4 [==============================] - 0s 2ms/step - loss: 0.5004 - accuracy: 1.0000
                var metrics = new TrainingMetrics { Epoch = epoch };

                // Split by " - " and get the part after "step - "
                var metricsPart = line.Split("step - ")[1];
                var metricsItems = metricsPart.Split(" - ");

                foreach (var item in metricsItems)
                {
                    var keyValue = item.Split(": ");
                    if (keyValue.Length != 2) continue;

                    var key = keyValue[0].Trim();
                    if (double.TryParse(keyValue[1].Trim(), out double value))
                    {
                        switch (key)
                        {
                            case "loss":
                                metrics.Loss = value;
                                // Since this is training loss, also set it as PurchaseOutputLoss
                                metrics.PurchaseOutputLoss = value;
                                break;
                            case "accuracy":
                                // Since this is training accuracy, set it as PurchaseOutputAccuracy
                                metrics.PurchaseOutputAccuracy = value;
                                break;
                        }
                    }
                }

                return metrics;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to parse metrics line: {Line}", line);
                return null;
            }
        }


        /// <summary>
        /// Get all recommendation analytics for a store.
        /// </summary>
        /// <param name="storeId"></param>
        /// <returns></returns>
        /// <exception cref="Exception"></exception>
        public async Task<ICollection<Recommendation>> GetStoreAnalyticsAsync(Guid storeId)
        {
            if (!DataValidationHelpers.IsValidGuid(storeId))
                throw new Exception("Invalid store id.");

            return await _appDbContext.RecommendationInteractions
                .Where(r => r.Store.Id == storeId)
                .Include(r => r.Customer)
                .Include(r => r.RecommendedProducts)
                .Include(r => r.InteractedProduct)
                .ToListAsync();
        }

        public async Task<Store> StoreAccessToken(string shopifyDomain, string accessToken)
        {
            try
            {
                _logger.LogInformation("Attempting to store access token for shop: {ShopifyDomain}", shopifyDomain);

                var existingStore = await _appDbContext.Stores
                    .FirstOrDefaultAsync(s => s.ShopifyDomain == shopifyDomain);

                if (existingStore == null)
                {
                    _logger.LogInformation("Creating new store record for: {ShopifyDomain}", shopifyDomain);
                    var newStore = new Store
                    {
                        Id = Guid.NewGuid(),
                        ShopifyDomain = shopifyDomain,
                        Name = shopifyDomain.Split('.')[0],
                        ShopifyAccessToken = accessToken,
                        Customers = new List<Customer>(),
                        Products = new List<Product>(),
                        Orders = new List<Order>(),
                        RecommendationInteractions = new List<Recommendation>()
                    };

                    await _appDbContext.Stores.AddAsync(newStore);
                    _logger.LogInformation("New store created with ID: {StoreId}", newStore.Id);
                    await _appDbContext.SaveChangesAsync();
                    return newStore;
                }
                else
                {
                    _logger.LogInformation("Updating access token for existing store: {ShopifyDomain}", shopifyDomain);

                    if (existingStore.ShopifyAccessToken != accessToken)
                    {
                        existingStore.ShopifyAccessToken = accessToken;
                        _appDbContext.Entry(existingStore).State = EntityState.Modified;
                        await _appDbContext.SaveChangesAsync();
                        _logger.LogInformation("Access token updated for store: {ShopifyDomain}", shopifyDomain);
                    }
                    else
                    {
                        _logger.LogInformation("Token unchanged for store: {ShopifyDomain}", shopifyDomain);
                    }

                    return existingStore;
                }
            }
            catch (DbUpdateConcurrencyException ex)
            {
                _logger.LogError(ex, "Concurrency conflict while updating store token for: {ShopifyDomain}", shopifyDomain);
                throw new StoreServiceException($"Concurrency conflict while updating token for {shopifyDomain}", ex);
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Database error while storing token for shop: {ShopifyDomain}", shopifyDomain);
                throw new StoreServiceException($"Database error while storing token for {shopifyDomain}", ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error storing access token for shop: {ShopifyDomain}", shopifyDomain);
                throw new StoreServiceException($"Failed to store access token for {shopifyDomain}", ex);
            }
        }

        public async Task<Store> GetStoreByDomain(string shopifyDomain)
        {
            try
            {
                _logger.LogInformation("Retrieving store information for: {ShopifyDomain}", shopifyDomain);

                var store = await _appDbContext.Stores
                    .FirstOrDefaultAsync(s => s.ShopifyDomain == shopifyDomain);

                if (store == null)
                {
                    _logger.LogWarning("Store not found for domain: {ShopifyDomain}", shopifyDomain);
                    throw new StoreNotFoundException($"Store not found for domain {shopifyDomain}");
                }

                return store;
            }
            catch (Exception ex) when (ex is not StoreNotFoundException)
            {
                _logger.LogError(ex, "Error retrieving store for domain: {ShopifyDomain}", shopifyDomain);
                throw new StoreServiceException($"Failed to retrieve store for {shopifyDomain}", ex);
            }
        }

        public async Task<string> GetAccessToken(string shopifyDomain)
        {
            try
            {
                _logger.LogInformation("Retrieving access token for: {ShopifyDomain}", shopifyDomain);

                var store = await _appDbContext.Stores
                    .FirstOrDefaultAsync(s => s.ShopifyDomain == shopifyDomain);

                if (store == null)
                {
                    _logger.LogWarning("Store not found for domain: {ShopifyDomain}", shopifyDomain);
                    return null;
                }

                return store.ShopifyAccessToken;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving access token for domain: {ShopifyDomain}", shopifyDomain);
                throw new StoreServiceException($"Failed to retrieve access token for {shopifyDomain}", ex);
            }
        }
        public async Task<StoreAnalytics> GetStoreAnalytics(string shopifyDomain)
        {
            try
            {
             
                var store = await _appDbContext.Stores
                    .Include(s => s.RecommendationInteractions)
                        .ThenInclude(r => r.Customer)
                    .Include(s => s.RecommendationInteractions)
                        .ThenInclude(r => r.InteractedProduct)
                    .Include(s => s.RecommendationInteractions)
                        .ThenInclude(r => r.RecommendedProducts)
                    .AsNoTracking()
                    .FirstOrDefaultAsync(s => s.ShopifyDomain == shopifyDomain);

                if (store == null)
                {
                    throw new StoreNotFoundException($"Store not found for domain {shopifyDomain}");
                }

                var interactions = store.RecommendationInteractions.ToList();

                
                const int IMPRESSIONS_PER_INTERACTION = 4; 

                
                var analytics = new StoreAnalytics
                {
                    
                    TotalRecommendationImpressions = interactions.Sum(r => r.ImpressionCount) * IMPRESSIONS_PER_INTERACTION,
                    UniqueCustomersShownRecommendations = interactions.Select(r => r.Customer.Id).Distinct().Count(),
                    
                    TotalClicks = interactions.Count(r => r.InteractionStatus == InteractionStatus.Clicked),
                    UniqueCustomersClicked = interactions
                        .Where(r => r.InteractionStatus == InteractionStatus.Clicked)
                        .Select(r => r.Customer.Id)
                        .Distinct()
                        .Count(),
                    TotalPurchases = interactions.Count(r => r.InteractionStatus == InteractionStatus.Purchased),
                    UniqueCustomersPurchased = interactions
                        .Where(r => r.InteractionStatus == InteractionStatus.Purchased)
                        .Select(r => r.Customer.Id)
                        .Distinct()
                        .Count()
                };

                
                analytics.ClickThroughRate = analytics.TotalRecommendationImpressions > 0
                    ? (double)analytics.TotalClicks / analytics.TotalRecommendationImpressions * 100
                    : 0;

                analytics.ConversionRate = analytics.TotalClicks > 0
                    ? (double)analytics.TotalPurchases / analytics.TotalClicks * 100
                    : 0;

                
                analytics.DailyMetrics = interactions
                    .GroupBy(r => r.LastImpressionDate.Date)
                    .OrderBy(g => g.Key)
                    .ToDictionary(
                        g => g.Key,
                        g =>
                        {
                            var dailyImpressions = g.Sum(r => r.ImpressionCount) * IMPRESSIONS_PER_INTERACTION;
                            var dailyClicks = g.Count(r => r.InteractionStatus == InteractionStatus.Clicked);
                            var dailyPurchases = g.Count(r => r.InteractionStatus == InteractionStatus.Purchased);

                            return new DailyMetrics
                            {
                                DailyImpressions = dailyImpressions,
                                DailyClicks = dailyClicks,
                                DailyPurchases = dailyPurchases,
                                UniqueCustomers = g.Select(r => r.Customer.Id).Distinct().Count(),
                                DailyClickThroughRate = dailyImpressions > 0
                                    ? (double)dailyClicks / dailyImpressions * 100
                                    : 0,
                                DailyConversionRate = dailyClicks > 0
                                    ? (double)dailyPurchases / dailyClicks * 100
                                    : 0
                            };
                        });

                
                var productMetrics = interactions
                    .SelectMany(interaction =>
                    {
                        var allProducts = new List<dynamic>();
                        var scaledImpressions = interaction.ImpressionCount * IMPRESSIONS_PER_INTERACTION;

                        
                        allProducts.Add(new
                        {
                            Product = interaction.InteractedProduct,
                            IsClicked = interaction.InteractionStatus == InteractionStatus.Clicked,
                            IsPurchased = interaction.InteractionStatus == InteractionStatus.Purchased,
                            ImpressionCount = scaledImpressions
                        });

                        allProducts.AddRange(interaction.RecommendedProducts.Select(rp => new
                        {
                            Product = rp,
                            IsClicked = false,
                            IsPurchased = false,
                            ImpressionCount = scaledImpressions
                        }));

                        return allProducts;
                    })
                    .GroupBy(x => x.Product.Id)
                    .Select(g =>
                    {
                        var totalImpressions = g.Sum(x => x.ImpressionCount);
                        var clicks = g.Count(x => x.IsClicked);
                        var purchases = g.Count(x => x.IsPurchased);

                        return new ProductPerformance
                        {
                            ProductId = g.Key.ToString(),
                            ProductName = g.First().Product.Name,
                            TimesRecommended = totalImpressions,
                            TimesClicked = clicks,
                            TimesPurchased = purchases,
                            ClickThroughRate = totalImpressions > 0
                                ? (double)clicks / totalImpressions * 100
                                : 0,
                            ConversionRate = clicks > 0
                                ? (double)purchases / clicks * 100
                                : 0
                        };
                    })
                    .OrderByDescending(p => p.TimesPurchased)
                    .ThenByDescending(p => p.TimesClicked)
                    .ThenByDescending(p => p.TimesRecommended)
                    .Take(4)
                    .ToList();

                analytics.TopPerformingProducts = productMetrics;

                return analytics;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving analytics for domain: {ShopifyDomain}", shopifyDomain);
                throw new StoreServiceException($"Failed to retrieve analytics for {shopifyDomain}", ex);
            }
        }

        private string NormalizeProductName(string productName)
        {
            if (productName.Contains("Red Snowboard", StringComparison.OrdinalIgnoreCase))
                return "Red Snowboard";

            if (productName.Contains("Binding Kit", StringComparison.OrdinalIgnoreCase))
                return "Premium Binding Kit";

            if (productName.Contains("Goggles", StringComparison.OrdinalIgnoreCase))
                return "Alpine Pro Goggles";

            if (productName.Contains("Snow Pants", StringComparison.OrdinalIgnoreCase))
                return "Pro Snow Pants";

            return productName;
        }


    }



    public class StoreServiceException : Exception
    {
        public StoreServiceException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }

    public class StoreNotFoundException : Exception
    {
        public StoreNotFoundException(string message)
            : base(message)
        {
        }
    }
}