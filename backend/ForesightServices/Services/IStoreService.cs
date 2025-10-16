using ForesightDomain.Models;

namespace ForesightServices.Services
{
    public interface IStoreService
    {
        Task<StoreAnalytics> GetStoreAnalytics(string storeDomain);
        Task<Store> StoreAccessToken(string shopifyDomain, string accessToken);
        Task<Store> GetStoreByDomain(string shopifyDomain);
        Task<string?> GetAccessToken(string shop);
        Task<TrainingResults> GetTrainingMetrics(string storeDomain, string environmentBasePath);

    }
}
