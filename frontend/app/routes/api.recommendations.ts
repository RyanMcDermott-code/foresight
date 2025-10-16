// app/routes/api.recommendations.ts
import { json } from "@remix-run/node";
import type { LoaderFunctionArgs } from "@remix-run/node";

interface ShopifyProduct {
  id: string;
  title: string;
  description: string;
  price: number;
  imageUrl: string;
  handle: string;
}

interface ApiResponse {
  isSuccessful: boolean;
  message: string;
  data: ShopifyProduct[];
}

export async function loader({ request }: LoaderFunctionArgs) {
  const url = new URL(request.url);
  const shopDomain = url.searchParams.get("shopDomain");

  if (!shopDomain) {
    return json({ success: false, error: 'Shop domain is required' }, { status: 400 });
  }

  try {
    const backendUrl = process.env.BACKEND_URL || 'http://localhost:8080';
    const response = await fetch(
      `${backendUrl}/api/recommendation/recommendations?shopDomain=${encodeURIComponent(shopDomain)}`,
      {
        method: 'GET',
        headers: { 'Accept': 'application/json' }
      }
    );

    if (!response.ok) {
      throw new Error(`Backend returned ${response.status}`);
    }

    const result: ApiResponse = await response.json();

    if (!result.isSuccessful) {
      throw new Error(result.message || 'Failed to get recommendations');
    }

    return json(result);
  } catch (error) {
    console.error('Recommendation error:', error);
    return json(
      { success: false, error: 'Failed to fetch recommendations' }, 
      { status: 500 }
    );
  }
}