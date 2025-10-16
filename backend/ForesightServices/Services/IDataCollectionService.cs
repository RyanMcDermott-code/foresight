using ForesightDomain.Models;

namespace ForesightServices.Services
{
    public interface IDataCollectionService
    {
        Task<bool> TrackRecommendationInteractionAsync(
            string shopifyDomain,
            string customerId,
            string productId,
            InteractionStatus status,
            RecommendationPlacement placement,
            List<string> recommendedProductIds);
        Task<IEnumerable<Recommendation>> GetInteractionsAsync(string shopifyDomain, DateTime startDate, DateTime endDate);
    }

}
