// app/routes/products.$handle.tsx
import { json } from "@remix-run/node";
import { useLoaderData } from "@remix-run/react";
import { authenticate } from "../shopify.server";
import { ProductRecommendations } from "../components/ProductRecommendations";
import type { LoaderFunctionArgs } from "@remix-run/node";
import { Page } from "@shopify/polaris";

interface LoaderData {
  product: {
    id: string;
    title: string;
    handle: string;
    description: string;
  };
  shop: string;
  customerId?: string; 
}

export async function loader({ request, params }: LoaderFunctionArgs) {
  const { admin, session } = await authenticate.admin(request);


  const { handle } = params;

  const response = await admin.graphql(
    `query getProduct($handle: String!) {
      product(handle: $handle) {
        id
        title
        handle
        description
      }
    }`,
    {
      variables: {
        handle,
      },
    }
  );

  const { data } = await response.json();

  const customerId = session.onlineAccessInfo?.associated_user?.id?.toString();

  return json<LoaderData>({
    product: data.product,
    shop: session.shop,
    customerId: customerId, 
  });
}

export default function ProductPage() {
    const { product, shop, customerId } = useLoaderData<typeof loader>();
  
    return (
      <Page>
        {/* Your existing product details */}
        
        {customerId && (
          <ProductRecommendations
            customerId={customerId}
            productId={product.id}
            shopDomain={shop}
          />
        )}
      </Page>
    );
  }