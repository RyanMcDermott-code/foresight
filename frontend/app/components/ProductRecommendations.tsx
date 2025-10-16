// app/components/ProductRecommendations.tsx
import { useEffect, useState } from 'react';
import { Card, BlockStack, Layout, Button, Spinner, Text, Box } from "@shopify/polaris";

interface ShopifyProduct {
  id: string;
  title: string;
  description: string;
  price: number;
  imageUrl: string;
  handle: string;
}

interface RecommendationResponse {
  isSuccessful: boolean;
  message: string;
  data: string[];
}

export function ProductRecommendations() {
  const [products, setProducts] = useState<ShopifyProduct[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    console.log('ProductRecommendations component mounted');
    
    const container = document.querySelector('[data-component="ProductRecommendations"]');
    console.log('Found container:', container);
    
    const shopDomain = container?.getAttribute('data-shop-domain') || '';
    const productId = container?.getAttribute('data-product-id') || '';
    const numRecommendations = container?.getAttribute('data-num-recommendations') || '5';
    
    console.log('Shop domain:', shopDomain);
    console.log('Product ID:', productId);

    if (!shopDomain || !productId) {
      console.error('Required attributes missing');
      setError('Required configuration missing');
      setLoading(false);
      return;
    }

    async function fetchProductDetails(productIds: string[]): Promise<ShopifyProduct[]> {
      try {
        const response = await fetch(`/api/products/batch`, {
          method: 'POST',
          headers: {
            'Content-Type': 'application/json',
          },
          body: JSON.stringify({ 
            shopName: shopDomain,
            productIds: productIds 
          })
        });

        if (!response.ok) {
          throw new Error(`HTTP error! status: ${response.status}`);
        }

        const data = await response.json();
        return data.products;
      } catch (error) {
        console.error('Error fetching product details:', error);
        throw error;
      }
    }

    async function fetchRecommendations() {
      try {
        const params = new URLSearchParams({
          shopName: shopDomain,
          productId: productId,
          numberOfRecommendations: numRecommendations
        });
        
        const recommendationsUrl = `/api/recommendation?${params.toString()}`;
        console.log('Fetching recommendations from:', recommendationsUrl);
        
        const response = await fetch(recommendationsUrl);
        if (!response.ok) {
          throw new Error(`HTTP error! status: ${response.status}`);
        }

        const result: RecommendationResponse = await response.json();
        console.log('Received recommendations:', result);
        
        if (!result.isSuccessful) {
          throw new Error(result.message || 'Failed to get recommendations');
        }

        const productDetails = await fetchProductDetails(result.data);
        setProducts(productDetails);
      } catch (err) {
        console.error('Fetch error:', err);
        setError(err instanceof Error ? err.message : 'An error occurred');
      } finally {
        setLoading(false);
      }
    }

    fetchRecommendations();
  }, []);

  if (loading) {
    return (
      <Card>
        <BlockStack align="center">
          <Spinner accessibilityLabel="Loading recommendations" size="large" />
          <Text as="p" variant="bodyMd">Loading recommendations...</Text>
        </BlockStack>
      </Card>
    );
  }

  if (error) {
    return (
      <Card>
        <BlockStack align="center">
          <Text as="p" tone="critical" variant="bodyMd">Error: {error}</Text>
        </BlockStack>
      </Card>
    );
  }

  if (!products.length) {
    return (
      <Card>
        <BlockStack align="center">
          <Text as="p" variant="bodyMd">No recommendations available</Text>
        </BlockStack>
      </Card>
    );
  }

  return (
    <Card>
      <BlockStack gap="400">
        <Text as="h2" variant="headingMd">
          Recommended Products
        </Text>
        <Layout>
          {products.map((product) => (
            <Layout.Section key={product.id} variant="oneThird">
              <Card>
                <div style={{ position: 'relative', paddingBottom: '100%' }}>
                  <img
                    alt={product.title}
                    src={product.imageUrl || '/api/placeholder/300/300'}
                    style={{
                      position: 'absolute',
                      inset: 0,
                      width: '100%',
                      height: '100%',
                      objectFit: 'cover'
                    }}
                  />
                </div>
                <Box padding="400">
                  <BlockStack gap="200">
                    <Text as="h3" variant="headingSm">
                      {product.title}
                    </Text>
                    <Text as="p" variant="bodyMd">
                      ${product.price.toFixed(2)}
                    </Text>
                    <Button
                      variant="primary"
                      onClick={() => {
                        window.location.href = `/products/${product.handle}`;
                      }}
                    >
                      View Product
                    </Button>
                  </BlockStack>
                </Box>
              </Card>
            </Layout.Section>
          ))}
        </Layout>
      </BlockStack>
    </Card>
  );
}