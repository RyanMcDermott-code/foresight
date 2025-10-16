export interface CustomerData {
    customerId: string;
    currentProduct: string;
    shopDomain: string;
    orderHistory: OrderHistory[];
    collections: string[];
    totalOrders: number;
    tags: string[];
  }
  
  export interface OrderHistory {
    orderId: string;
    products: ProductInfo[];
    createdAt: string;
  }
  
  export interface ProductInfo {
    productId: string;
    variantId: string;
    quantity: number;
    price: string;
  }
  
  export interface RecommendationResponse {
    isSuccessful: boolean;
    message: string;
    data: RecommendedProduct[];
  }
  
  export interface RecommendedProduct {
    id: string;
    title: string;
    handle: string;
    price: string;
    compareAtPrice: string;
    featuredImage: {
      url: string;
      altText: string;
    };
    available: boolean;
    tags: string[];
  }