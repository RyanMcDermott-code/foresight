using ForesightDomain.Models;
using Microsoft.Extensions.Logging;
using GraphQL.Client.Http;
using GraphQL.Client.Serializer.Newtonsoft;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace ForesightServices.Services
{
    public class ShopifyService : IShopifyService
    {
        private readonly ILogger<ShopifyService> _logger;

        public ShopifyService(ILogger<ShopifyService> logger)
        {
            _logger = logger;
        }

        public async Task<List<ProductDetails>> GetProductDetailsByIds(string shopDomain, string accessToken, List<string> productIds)
        {
            try
            {
                using var graphQLClient = new GraphQLHttpClient(
                    new GraphQLHttpClientOptions
                    {
                        EndPoint = new Uri($"https://{shopDomain}/admin/api/2024-01/graphql.json")
                    },
                    new NewtonsoftJsonSerializer()
                );

                graphQLClient.HttpClient.DefaultRequestHeaders.Add("X-Shopify-Access-Token", accessToken);

                var query = @"
                query GetProducts($ids: [ID!]!) {
                    nodes(ids: $ids) {
                        ... on Product {
                            id
                            title
                            handle
                            featuredImage {
                                url
                            }
                            variants(first: 1) {
                                edges {
                                    node {
                                        price
                                    }
                                }
                            }
                        }
                    }
                }";

                var request = new GraphQL.GraphQLRequest
                {
                    Query = query,
                    Variables = new { ids = productIds.Select(id => $"gid://shopify/Product/{id}").ToList() }
                };

                var response = await graphQLClient.SendQueryAsync<JObject>(request);

                if (response?.Data == null)
                {
                    _logger.LogError("No data received from Shopify");
                    return new List<ProductDetails>();
                }

                var products = new List<ProductDetails>();
                var nodes = response.Data["nodes"] as JArray;

                if (nodes == null)
                {
                    _logger.LogError("No nodes found in response");
                    return new List<ProductDetails>();
                }

                foreach (var node in nodes)
                {
                    try
                    {
                        var variantsEdges = node["variants"]?["edges"] as JArray;
                        var firstVariant = variantsEdges?.FirstOrDefault();
                        var price = firstVariant?["node"]?["price"]?.ToString();

                        products.Add(new ProductDetails
                        {
                            Id = node["id"]?.ToString()?.Split('/').Last(),
                            Title = node["title"]?.ToString(),
                            Handle = node["handle"]?.ToString(),
                            ImageUrl = node["featuredImage"]?["url"]?.ToString(),
                            Price = !string.IsNullOrEmpty(price) ? decimal.Parse(price) : 0m
                        });
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error parsing product node: {Node}", node.ToString());
                        continue;
                    }
                }

                return products;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching product details from Shopify for shop {ShopDomain}", shopDomain);
                throw;
            }
        }
    }
}