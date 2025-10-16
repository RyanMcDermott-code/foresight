namespace ForesightDAL.DALs
{
    public interface IAiDAL
    {
        /// <summary>
        /// Trains a NCF recommendation model based on the store's order history.
        /// </summary>
        /// <param name="shopName">The name of the customer's Shopify Store</param>
        /// <param name="shopOrderHistory">The store's order history</param>
        /// <param name="environmentBasePath">The system file path of the running application. Needed to store and load ML models</param>
        /// <returns>True if the model was trained successfully. Will log if failed.</returns>
        Task<bool> TrainRecommendationModel(string shopName, List<ShopifySharp.Order> shopOrderHistory, string environmentBasePath);

        /// <summary>
        /// Checks if a trained model exists for the store
        /// </summary>
        /// <param name="shopName"></param>
        /// <param name="environmentBasePath"></param>
        /// <returns></returns>
        Task<bool> ModelExists(string shopName, string environmentBasePath);

        /// <summary>
        /// Returns a list of productIds recommended based on the productID 
        /// </summary>
        /// <param name="shopName">The name of the customer's Shopify Store</param>
        /// <param name="productId">The Shopify productID</param>
        /// <param name="environmentBasePath">The system file path of the running application. Needed to store and load ML models</param>
        /// <param name="numberOfRecommendations">The number of product recommendations that should be returned. Default is 10</param>
        /// <returns>String array of shopify product ids.</returns>
        Task<List<string>> GetProductRecommendations(string shopName, string productId, string environmentBasePath, int numberOfRecommendations = 10);
    }
}
