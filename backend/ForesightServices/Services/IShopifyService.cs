using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ForesightDomain.Models;

namespace ForesightServices.Services 
{ 
public interface IShopifyService
{
    Task<List<ProductDetails>> GetProductDetailsByIds(string shopDomain, string accessToken, List<string> productIds);
}
}
