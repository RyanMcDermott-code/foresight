using ForesightServices.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ForesightAPIs.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly HttpClient _httpClient;
        private readonly ILogger<AuthController> _logger;
        private readonly IStoreService _storeService;

        public AuthController(IConfiguration configuration,
                            IHttpClientFactory httpClientFactory,
                            ILogger<AuthController> logger,
                            IStoreService storeService)
        {
            _configuration = configuration;
            _httpClient = httpClientFactory.CreateClient();
            _logger = logger;
            _storeService = storeService;
        }

        public class ShopifyAuthRequest
        {
            public string Shop { get; set; }
            public string OfflineToken { get; set; }
            public DateTime Timestamp { get; set; }
        }

        [HttpPost("shopify")]
        public async Task<IActionResult> StoreShopifyAuth([FromBody] ShopifyAuthRequest request)
        {
            try
            {
                if (string.IsNullOrEmpty(request.Shop) || string.IsNullOrEmpty(request.OfflineToken))
                {
                    return BadRequest("Shop and OfflineToken are required");
                }

                if (!request.OfflineToken.StartsWith("shpua_"))
                {
                    return BadRequest("Invalid token format");
                }

                await StoreAccessToken(request.Shop, request.OfflineToken);

                _logger.LogInformation("Successfully stored access token for shop: {Shop}", request.Shop);

                return Ok(new
                {
                    success = true,
                    message = "Access token stored successfully"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to store Shopify auth for shop: {Shop}", request.Shop);
                return StatusCode(500, new
                {
                    success = false,
                    error = "Failed to store access token"
                });
            }
        }

        private async Task StoreAccessToken(string shop, string accessToken)
        {
            try
            {
                await _storeService.StoreAccessToken(shop, accessToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to store access token for shop {Shop}", shop);
                throw;
            }
        }
    }
}