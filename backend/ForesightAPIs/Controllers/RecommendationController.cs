using ForesightDomain.Models;
using ForesightServices.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

[ApiController]
[Route("api/[controller]")]
public class RecommendationController : ControllerBase
{
    private readonly IAiService _aiService;
    private readonly IStoreService _storeService;
    private readonly IShopifyService _shopifyService;
    private readonly IWebHostEnvironment _webHostEnvironment;
    private readonly ILogger<RecommendationController> _logger;
    private readonly IMemoryCache _cache;
    private static readonly TimeSpan DefaultCacheDuration = TimeSpan.FromMinutes(30);

    public RecommendationController(
        IAiService aiService,
        IStoreService storeService,
        IShopifyService shopifyService,
        IWebHostEnvironment webHostEnvironment,
        ILogger<RecommendationController> logger,
        IMemoryCache cache)
    {
        _aiService = aiService;
        _storeService = storeService;
        _shopifyService = shopifyService;
        _webHostEnvironment = webHostEnvironment;
        _logger = logger;
        _cache = cache;
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<GetRecommendationResponse>>> GetRecommendation(
        [FromBody] GetRecommendationRequest request)
    {
        if (request == null ||
            string.IsNullOrEmpty(request.ShopName) ||
            string.IsNullOrEmpty(request.ProductId))
        {
            return BadRequest(new ApiResponse<GetRecommendationResponse>(
                data: null,
                isSuccessful: false,
                message: "Invalid request"
            ));
        }

        try
        {
            var cacheKey = $"recommendations:{request.ShopName}:{request.ProductId}:{request.NumberOfRecommendations}";

            if (_cache.TryGetValue<GetRecommendationResponse>(cacheKey, out var cachedResponse))
            {
                return Ok(new ApiResponse<GetRecommendationResponse>(
                    data: cachedResponse,
                    isSuccessful: true,
                    message: string.Empty));
            }
 
            var accessToken = await GetCachedAccessToken(request.ShopName);
            if (string.IsNullOrEmpty(accessToken))
            {
                return BadRequest(new ApiResponse<GetRecommendationResponse>(
                    data: null,
                    isSuccessful: false,
                    message: "Store access token not found"
                ));
            }

            var recommendedIds = await _aiService.GetProductRecommendations(
                request.ShopName,
                request.ProductId,
                _webHostEnvironment.ContentRootPath,
                request.NumberOfRecommendations);

            if (!recommendedIds.Any())
            {
                var emptyResponse = new GetRecommendationResponse { Products = new List<ProductDetails>() };
                _cache.Set(cacheKey, emptyResponse, DefaultCacheDuration);

                return Ok(new ApiResponse<GetRecommendationResponse>(
                    data: emptyResponse,
                    isSuccessful: true,
                    message: "No recommendations available"));
            }
    
            var productDetails = await GetCachedProductDetails(
                request.ShopName,
                accessToken,
                recommendedIds);

            var response = new GetRecommendationResponse { Products = productDetails };

            _cache.Set(cacheKey, response, DefaultCacheDuration);

            return Ok(new ApiResponse<GetRecommendationResponse>(
                data: response,
                isSuccessful: true,
                message: string.Empty));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting recommendations for shop {ShopName}", request.ShopName);
            return BadRequest(new ApiResponse<GetRecommendationResponse>(
                data: null,
                isSuccessful: false,
                message: $"Failed to get recommendations: {ex.Message}"
            ));
        }
    }

    private async Task<string> GetCachedAccessToken(string shopName)
    {
        var cacheKey = $"access_token:{shopName}";

        if (!_cache.TryGetValue<string>(cacheKey, out var accessToken))
        {
            accessToken = await _storeService.GetAccessToken(shopName);
            if (!string.IsNullOrEmpty(accessToken))
            {
                _cache.Set(cacheKey, accessToken, TimeSpan.FromHours(1));
            }
        }

        return accessToken;
    }

    private async Task<List<ProductDetails>> GetCachedProductDetails(
        string shopName,
        string accessToken,
        List<string> productIds)
    {
        var result = new List<ProductDetails>();
        var productsToFetch = new List<string>();

        foreach (var productId in productIds)
        {
            var cacheKey = $"product_details:{shopName}:{productId}";
            if (_cache.TryGetValue<ProductDetails>(cacheKey, out var cachedProduct))
            {
                result.Add(cachedProduct);
            }
            else
            {
                productsToFetch.Add(productId);
            }
        }

        if (productsToFetch.Any())
        {
            var fetchedProducts = await _shopifyService.GetProductDetailsByIds(
                shopName,
                accessToken,
                productsToFetch);

            foreach (var product in fetchedProducts)
            {
                var cacheKey = $"product_details:{shopName}:{product.Id}";
                _cache.Set(cacheKey, product, TimeSpan.FromHours(1));
                result.Add(product);
            }
        }

        return result;
    }
}