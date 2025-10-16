using Microsoft.AspNetCore.Mvc;
using ForesightServices.Services;
using ForesightDomain.Models;

namespace ForesightAPIs.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class StoreController : ControllerBase
    {
        private readonly IStoreService _storeService;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public StoreController(
            IStoreService storeService,
            IWebHostEnvironment webHostEnvironment)
        {
            _storeService = storeService;
            _webHostEnvironment = webHostEnvironment;
        }

        [HttpGet("ping")]
        public async Task<ActionResult<ApiResponse<string>>> Ping()
        {
            try
            {
                return Ok(new ApiResponse<string>(
                    data: "data: pong",
                    isSuccessful: true,
                    message: "message: pong"));
            }
            catch (Exception ex)
            {
                return BadRequest(new ApiResponse<string>(
                    data: null,
                    isSuccessful: false,
                    message: $"Failed to ping: {ex.Message}"
                ));
            }
        }


        [HttpGet("training-graph/{shopifyDomain}")]
        public async Task<ActionResult<ApiResponse<TrainingResults>>> GetTrainingGraph(string shopifyDomain)
        {
            try
            {
                var metrics = await _storeService.GetTrainingMetrics(
                    shopifyDomain,
                    _webHostEnvironment.ContentRootPath);

                return Ok(new ApiResponse<TrainingResults>(
                    data: metrics,
                    isSuccessful: true,
                    message: string.Empty
                ));
            }
            catch (FileNotFoundException ex)
            {
                return NotFound(new ApiResponse<TrainingResults>(
                    data: null,
                    isSuccessful: false,
                    message: ex.Message
                ));
            }
            catch (Exception ex)
            {
                return BadRequest(new ApiResponse<TrainingResults>(
                    data: null,
                    isSuccessful: false,
                    message: $"Failed to retrieve training metrics: {ex.Message}"
                ));
            }
        }

        [HttpGet("business-analytics/{shopifyDomain}")]
        public async Task<ActionResult<ApiResponse<StoreAnalytics>>> GetStoreAnalytics(string shopifyDomain)
        {
            try
            {
                var analytics = await _storeService.GetStoreAnalytics(shopifyDomain);
                return Ok(new ApiResponse<StoreAnalytics>(
                        data: analytics,
                        isSuccessful: true,
                        message: string.Empty
                    ));
            }
            catch (FileNotFoundException ex)
            {
                return NotFound(new ApiResponse<StoreAnalytics>(
                    data: null,
                    isSuccessful: false,
                    message: ex.Message
                ));
            }
            catch (Exception ex)
            {
                return BadRequest(new ApiResponse<StoreAnalytics>(
                    data: null,
                    isSuccessful: false,
                    message: $"Failed to retrieve analytics metrics: {ex.Message}"
                ));
            }
        }
    }
}