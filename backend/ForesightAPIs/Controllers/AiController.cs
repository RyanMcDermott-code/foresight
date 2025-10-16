using ForesightDomain.Models;
using ForesightServices.Services;
using Microsoft.AspNetCore.Mvc;

namespace ForesightAPIs.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AiController : ControllerBase
    {
        private readonly IAiService _aiService;
        private readonly IWebHostEnvironment _webHostEnvironment;
        private readonly ILogger<AiController> _logger;

        public AiController(
            IAiService aiService,
            IWebHostEnvironment webHostEnvironment,
            ILogger<AiController> logger)
        {
            _aiService = aiService;
            _webHostEnvironment = webHostEnvironment;
            _logger = logger;
        }

        [HttpPost("train/{shopName}")]
        public async Task<ActionResult<ApiResponse<bool>>> TrainModel(string shopName)
        {
            try
            {
                var result = await _aiService.TrainRecommendationModel(
                    shopName,
                    _webHostEnvironment.ContentRootPath);

                return Ok(new ApiResponse<bool>(
                    data: result,
                    isSuccessful: true,
                    message: result ? "Model trained successfully" : "No data available for training"
                ));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error training model for shop {ShopName}", shopName);
                return BadRequest(new ApiResponse<bool>(
                    data: false,
                    isSuccessful: false,
                    message: $"Failed to train model: {ex.Message}"
                ));
            }
        }

    }
}
