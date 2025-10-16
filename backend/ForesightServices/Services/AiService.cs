using ForesightDAL.DALs;
using ForesightServices.Helpers;
using ForesightServices.Services;
using Microsoft.Extensions.Logging;
using ShopifySharp.Filters;
using ShopifySharp;
using System.Linq;

public class AiService : IAiService
{
    private readonly IAiDAL _aiDal;
    private readonly IStoreService _storeService;
    private readonly ILogger<AiService> _logger;

    public AiService(
        IAiDAL aiDAL,
        IStoreService storeService,
        ILogger<AiService> logger)
    {
        _aiDal = aiDAL;
        _storeService = storeService;
        _logger = logger;
    }

    public async Task<List<string>> GetProductRecommendations(
        string shopName,
        string productId,
        string environmentBasePath,
        int numberOfRecommendations = 10)
    {
        try
        {
            var modelExists = await _aiDal.ModelExists(shopName, environmentBasePath);
            if (!modelExists)
            {
                _logger.LogWarning("No trained model found for shop {ShopName}", shopName);
                return new List<string>();
            }

            return await _aiDal.GetProductRecommendations(
                shopName,
                productId,
                environmentBasePath,
                numberOfRecommendations);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting recommendations for shop {ShopName}", shopName);
            throw;
        }
    }

    public async Task<bool> TrainRecommendationModel(string shopName, string environmentBasePath)
    {
        try
        {
            _logger.LogInformation("Starting model training process for {ShopName}", shopName);

            var orders = await GetAllShopifyOrdersAsync(shopName);

            var earliestDate = orders.Where(o => o.CreatedAt.HasValue)
                                    .Min(o => o.CreatedAt.Value)
                                    .ToString("yyyy-MM-dd");
            var latestDate = orders.Where(o => o.CreatedAt.HasValue)
                                  .Max(o => o.CreatedAt.Value)
                                  .ToString("yyyy-MM-dd");

            _logger.LogInformation("Order collection complete for {ShopName}. Order count: {OrderCount}. Date range: {EarliestDate} to {LatestDate}",
                shopName,
                orders.Count,
                earliestDate,
                latestDate);

            var customerCount = orders.Select(o => o.Customer.Id).Distinct().Count();
            var totalLineItems = orders.Sum(o => o.LineItems?.Count() ?? 0);
            var uniqueProducts = orders.Where(o => o.LineItems != null)
                                      .SelectMany(o => o.LineItems)
                                      .Select(l => l.ProductId)
                                      .Distinct()
                                      .Count();

            _logger.LogInformation("Order Statistics for {ShopName}:\n" +
                "Total Orders: {OrderCount}\n" +
                "Unique Customers: {CustomerCount}\n" +
                "Total Line Items: {LineItemCount}\n" +
                "Unique Products: {ProductCount}",
                shopName, orders.Count, customerCount, totalLineItems, uniqueProducts);

            if (!orders.Any())
            {
                _logger.LogWarning("No orders available for training model for shop {ShopName}", shopName);
                return false;
            }

            return await _aiDal.TrainRecommendationModel(shopName, orders, environmentBasePath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error training model for shop {ShopName}", shopName);
            throw;
        }
    }

    private async Task<List<Order>> GetAllShopifyOrdersAsync(string shopName)
    {
        try
        {
            var accessToken = await _storeService.GetAccessToken(shopName);
            if (string.IsNullOrEmpty(accessToken))
            {
                _logger.LogError("No access token found for shop {ShopName}", shopName);
                return new List<Order>();
            }

            var orderService = new OrderService(shopName, accessToken);
            var orders = new List<Order>();
            long? lastId = null;
            int batchCount = 0;
            int totalApiOrders = 0;

            do
            {
                try
                {
                    var orderFilter = new OrderListFilter
                    {
                        Limit = 250,
                        Status = "any",
                        SinceId = lastId
                    };

                    var result = await orderService.ListAsync(orderFilter);
                    var currentPage = result.Items;
                    totalApiOrders += currentPage.Count();

                    if (!currentPage.Any())
                    {
                        _logger.LogInformation("No more orders found for {ShopName}", shopName);
                        break;
                    }

                    _logger.LogInformation("Processing batch {BatchCount}: {Count} orders",
                         batchCount + 1,
                         currentPage.Count());

                    foreach (var order in currentPage)
                    {
                        if (order.Customer?.Id != null &&
                            order.LineItems != null &&
                            order.LineItems.Any())
                        {
                            foreach (var item in order.LineItems)
                            {
                                _logger.LogInformation("Raw line item in order {OrderId}: " +
                                    "ProductId: {ProductId}, " +
                                    "ProductId.HasValue: {HasValue}, " +
                                    "Title: {Title}, " +
                                    "VariantId: {VariantId}",
                                    order.Id,
                                    item.ProductId,
                                    item.ProductId.HasValue,
                                    item.Title,
                                    item.VariantId);
                            }

                            var lineItems = order.LineItems
                                .Where(item => item.ProductId.HasValue)
                                .Select(item => new LineItem { ProductId = item.ProductId.Value })
                                .ToList();

                            if (lineItems.Any())
                            {
                                orders.Add(new Order
                                {
                                    CreatedAt = order.CreatedAt.HasValue
                                        ? DateTime.Parse(DateFormatter.TransformDateFromDateTime(order.CreatedAt.Value.Date))
                                        : DateTime.MinValue,
                                    Customer = new Customer { Id = order.Customer.Id },
                                    LineItems = lineItems
                                });
                            }
                            else
                            {
                                _logger.LogWarning("Order {OrderId} has {LineItemCount} line items but none with valid ProductIds. First line item: {@FirstItem}",
                                    order.Id,
                                    order.LineItems.Count(),
                                    order.LineItems.FirstOrDefault());
                            }
                        }
                    }

                    lastId = currentPage.Last().Id;
                    batchCount++;

                    _logger.LogInformation("Batch {BatchCount} complete. Orders collected: {OrderCount}",
                        batchCount, orders.Count);

                    await Task.Delay(200);
                }
                catch (ShopifyRateLimitException)
                {
                    _logger.LogWarning("Rate limit hit. Waiting before retry...");
                    await Task.Delay(1000);
                    continue;
                }

            } while (lastId.HasValue);

            _logger.LogInformation("Order collection complete. Total orders: {OrderCount}", orders.Count);

            return orders;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching orders for shop {ShopName}", shopName);
            throw;
        }
    }
}