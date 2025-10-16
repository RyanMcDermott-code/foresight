using ForesightDomain.Models;
using Microsoft.AspNetCore.Mvc;
using ForesightServices.Services;
using ShopifySharp;

namespace ForesightAPIs.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DataCollectionController : ControllerBase
    {
        private readonly IDataCollectionService _dataCollectionService;
        private readonly ILogger<DataCollectionController> _logger;

        public DataCollectionController(
            IDataCollectionService dataCollectionService,
            ILogger<DataCollectionController> logger)
        {
            _dataCollectionService = dataCollectionService;
            _logger = logger;
        }

        public class TrackingRequest
        {
            public string ShopifyDomain { get; set; }
            public string CustomerId { get; set; }
            public string ProductId { get; set; }
            public InteractionStatus Status { get; set; }
            public RecommendationPlacement Location { get; set; }
            public List<string> RecommendedProductIds { get; set; }
        }

        [HttpPost("track")]
        public async Task<IActionResult> TrackInteraction([FromBody] TrackingRequest request)
        {
            if (request == null) return BadRequest();

            try
            {
                var result = await _dataCollectionService.TrackRecommendationInteractionAsync(
                    request.ShopifyDomain,
                    request.CustomerId,
                    request.ProductId,
                    request.Status,
                    request.Location,
                    request.RecommendedProductIds
                );
                return result ? Ok() : BadRequest("Failed to track interaction");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in TrackInteraction endpoint");
                return StatusCode(500, "Internal server error");
            }
        }
    }
}