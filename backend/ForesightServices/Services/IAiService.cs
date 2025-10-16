using ForesightDomain.Models;

namespace ForesightServices.Services
{
    public interface IAiService
    {
        /// <summary>
        /// Returns a list of productIds recommended based on the productID. 
        /// If a model does not exist, a model will be trained based on the store's order history
        /// </summary>
        /// <param name="shopName">The name of the customer's Shopify Store</param>
        /// <param name="productId">The Shopify productID</param>
        /// <param name="environmentBasePath">The system file path of the running application. Needed to store and load ML models</param>
        /// <param name="numberOfRecommendations">The number of product recommendations that should be returned. Default is 10</param>
        /// <returns>String array of shopify product ids.</returns>

        Task<bool> TrainRecommendationModel(string shopName, string environmentBasePath);
        Task<List<string>> GetProductRecommendations(string shopName, string productId, string environmentBasePath, int numberOfRecommendations);


    }
}
