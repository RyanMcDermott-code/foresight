import { useEffect } from "react";
import type { ActionFunctionArgs, LoaderFunctionArgs } from "@remix-run/node";
import { json } from "@remix-run/node";
import { useFetcher } from "@remix-run/react";
import {
  Page,
  Layout,
  Text,
  Card,
  BlockStack,
  Box,
  InlineStack,
  Banner,
  ProgressBar
} from "@shopify/polaris";
import { TitleBar, useAppBridge } from "@shopify/app-bridge-react";
import { authenticate } from "../shopify.server";
import prisma from "../db.server";

type SuccessResponse = {
  success: true;
  message: string;
};

type ErrorResponse = {
  success: false;
  error: string;
};

type ActionResponse = SuccessResponse | ErrorResponse;

export const loader = async ({ request }: LoaderFunctionArgs) => {
  await authenticate.admin(request);
  return null;
};

export const action = async ({ request }: ActionFunctionArgs) => {
  const { admin, session } = await authenticate.admin(request);
 
  const formData = await request.formData();
  const intent = formData.get("intent");

  if (intent === "send-token") {
    try {
      const shop = session.shop;

      const offlineSession = await prisma.session.findFirst({
        where: {
          shop: shop,
          isOnline: false,
          accessToken: {
            startsWith: 'shpua_'
          }
        },
        orderBy: {
          id: 'desc',
        },
        select: {
          accessToken: true
        }
      });

      if (!offlineSession?.accessToken) {
        return json<ErrorResponse>({ 
          success: false, 
          error: "No offline token found" 
        }, { status: 404 });
      }

      const response = await fetch(`${process.env.BACKEND_API_URL}/api/auth/shopify`, {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          'Authorization': `Bearer ${process.env.BACKEND_API_KEY}`,
        },
        body: JSON.stringify({
          shop,
          offlineToken: offlineSession.accessToken,
          timestamp: new Date().toISOString(),
        }),
      });

      if (!response.ok) {
        throw new Error(`Failed to send token: ${response.statusText}`);
      }

      return json<SuccessResponse>({ 
        success: true, 
        message: "Token sent successfully" 
      });
    } catch (error) {
      console.error('Error sending token:', error);
      return json<ErrorResponse>({ 
        success: false, 
        error: "Failed to send token" 
      }, { status: 500 });
    }
  }

  return json<ErrorResponse>({ 
    success: false, 
    error: "Invalid intent" 
  }, { status: 400 });
};

export default function Index() {
  const fetcher = useFetcher<ActionResponse>();
  const shopify = useAppBridge();

  useEffect(() => {
    if (fetcher.state === "idle" && !fetcher.data) {
      fetcher.submit(
        { intent: "send-token" },
        { method: "POST" }
      );
    }
    
    if (fetcher.data && 'success' in fetcher.data && fetcher.data.success) {
      shopify.toast.show("Setup completed successfully");
    } else if (fetcher.data && 'error' in fetcher.data) {
      shopify.toast.show(fetcher.data.error, { isError: true });
    }
  }, [fetcher, shopify]);

  const isSettingUp = fetcher.state !== "idle" || !fetcher.data;
  const setupSuccessful = fetcher.data && 'success' in fetcher.data && fetcher.data.success;

  return (
    <Page>
      <TitleBar title="AI Product Recommendations" />
      <BlockStack gap="500">
        {isSettingUp ? (
          <Card>
            <BlockStack gap="400">
              <Text as="h2" variant="headingMd">
                Setting up your store...
              </Text>
              <ProgressBar progress={50} />
              <Text as="p" variant="bodyMd">
                We're configuring your store for AI-powered product recommendations. This will only take a moment.
              </Text>
            </BlockStack>
          </Card>
        ) : setupSuccessful ? (
          <>
            <Banner tone="success">
              <Text as="p">
                Your store has been successfully connected! The AI recommendation engine is now ready to start learning from your store's data.
              </Text>
            </Banner>
            
            <Card>
              <BlockStack gap="400">
                <Text as="h2" variant="headingLg">
                  Welcome to Foresight Product Recommendations!
                </Text>
                <Text as="p" variant="bodyMd">
                  Thank you for installing our app. We're excited to help you boost your sales with AI-powered product recommendations.
                </Text>
                
                <Text as="h3" variant="headingMd">
                  What happens next?
                </Text>
                <Text as="p" variant="bodyMd">
                  1. Our AI engine will begin analyzing your store's order history to understand product relationships and customer preferences.
                </Text>
                <Text as="p" variant="bodyMd">
                  2. The initial training process will take place automatically in the background. You can view the training progress and metrics in the "Training Metrics" section.
                </Text>
                <Text as="p" variant="bodyMd">
                  3. Once training is complete, product recommendations will automatically appear on your product pages.
                </Text>
                
                <Text as="h3" variant="headingMd">
                  Where to find your data
                </Text>
                <Text as="p" variant="bodyMd">
                  • View recommendation performance and customer engagement in the "Analytics" section
                </Text>
                <Text as="p" variant="bodyMd">
                  • Monitor AI model training progress and accuracy in the "Training Metrics" section
                </Text>
              </BlockStack>
            </Card>
          </>
        ) : (
          <Banner tone="critical">
            <Text as="p">
              There was an error setting up your store. Please try refreshing the page or contact support if the issue persists.
            </Text>
          </Banner>
        )}
      </BlockStack>
    </Page>
  );
}