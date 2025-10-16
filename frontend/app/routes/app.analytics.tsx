import { useState } from "react";
import { useLoaderData } from "@remix-run/react";
import { Page, Card, Text, BlockStack, Banner, Layout } from "@shopify/polaris";
import { TitleBar } from "@shopify/app-bridge-react";
import { 
  LineChart, 
  Line, 
  XAxis, 
  YAxis, 
  CartesianGrid, 
  Tooltip, 
  Legend,
  ResponsiveContainer,
  BarChart,
  Bar
} from "recharts";
import { json } from "@remix-run/node";
import type { LoaderFunction } from "@remix-run/node";
import { authenticate } from "../shopify.server";

type DailyMetric = {
  dailyImpressions: number;
  dailyClicks: number;
  dailyPurchases: number;
  uniqueCustomers: number;
  dailyClickThroughRate: number;
  dailyConversionRate: number;
};

type TopPerformingProduct = {
  productId: string;
  productName: string;
  timesRecommended: number;
  timesClicked: number;
  timesPurchased: number;
  clickThroughRate: number;
  conversionRate: number;
};

type AnalyticsData = {
  totalRecommendationImpressions: number;
  uniqueCustomersShownRecommendations: number;
  totalClicks: number;
  uniqueCustomersPurchased: number;
  totalPurchases: number;
  clickThroughRate: number;
  conversionRate: number;
  dailyMetrics: { [key: string]: DailyMetric };
  topPerformingProducts: TopPerformingProduct[];
};

type LoaderData = {
  analytics: {
    isSuccessful: boolean;
    message: string;
    data: AnalyticsData;
  };
  error?: string;
};

export const loader: LoaderFunction = async ({ request }) => {
  try {
    console.log("Starting loader function");
    
    const { session } = await authenticate.admin(request);
    console.log("Got session:", session?.shop);
    
    const shop = session.shop;
    const apiUrl = process.env.BACKEND_API_URL;
    const apiKey = process.env.API_SECRET_KEY;

    console.log("Environment check:", {
      hasApiUrl: !!apiUrl,
      hasApiKey: !!apiKey,
      shopDomain: shop
    });

    if (!apiUrl || !apiKey) {
      throw new Error('Missing required environment variables');
    }

    const url = `${apiUrl}/api/Store/business-analytics/${shop}`;
    console.log('Attempting to fetch from:', url);

    const response = await fetch(url, {
      headers: {
        'Authorization': `Bearer ${apiKey}`,
      },
    });

    console.log('Response status:', response.status);

    if (!response.ok) {
      const errorText = await response.text();
      console.error('API response error:', {
        status: response.status,
        statusText: response.statusText,
        body: errorText
      });
      throw new Error(`API responded with status ${response.status}: ${errorText}`);
    }

    const responseData = await response.json();
    console.log('API Response data:', responseData);

    if (!responseData) {
      throw new Error('No data received from API');
    }

    return json({ analytics: responseData });
  } catch (error) {
    console.error('Detailed loader error:', error);
    return json({ 
      error: error instanceof Error ? error.message : "Failed to fetch analytics data" 
    });
  }
};

const StoreAnalyticsPage = () => {
  const loaderData = useLoaderData<LoaderData>();
  const analytics = loaderData?.analytics?.data;
  const error = loaderData?.error;

  const dailyMetricsData = analytics ? Object.entries(analytics.dailyMetrics).map(([date, metrics]) => ({
    date: new Date(date).toLocaleDateString(),
    impressions: metrics.dailyImpressions,
    clicks: metrics.dailyClicks,
    purchases: metrics.dailyPurchases,
    ctr: metrics.dailyClickThroughRate,
    conversionRate: metrics.dailyConversionRate
  })).sort((a, b) => new Date(a.date).getTime() - new Date(b.date).getTime()) : [];

  const CustomTooltip = ({ active, payload, label }: any) => {
    if (active && payload && payload.length) {
      return (
        <div className="bg-white p-4 shadow-lg rounded-lg border border-gray-200">
          <p className="font-medium text-gray-900">{label}</p>
          {payload.map((entry: any, index: number) => (
            <p key={index} className="text-sm" style={{ color: entry.color }}>
              {`${entry.name}: ${entry.value.toFixed(2)}${entry.name.includes('Rate') ? '%' : ''}`}
            </p>
          ))}
        </div>
      );
    }
    return null;
  };

  if (error) {
    return (
      <Page>
        <TitleBar title="Store Analytics" />
        <Banner tone="critical">
          <p>Failed to load analytics: {error}</p>
        </Banner>
      </Page>
    );
  }

  if (!analytics) {
    return (
      <Page>
        <TitleBar title="Store Analytics" />
        <Card>
          <BlockStack gap="400">
            <Text as="p" variant="bodyMd">Loading analytics...</Text>
          </BlockStack>
        </Card>
      </Page>
    );
  }

  return (
    <Page fullWidth>
      <TitleBar title="Store Analytics" />
      <BlockStack gap="500">
        {/* Summary Cards */}
        <Layout>
          <Layout.Section variant="oneThird">
            <Card>
              <BlockStack gap="400">
                <Text as="h3" variant="headingMd">Total Impressions</Text>
                <Text as="p" variant="headingXl">{analytics.totalRecommendationImpressions.toLocaleString()}</Text>
              </BlockStack>
            </Card>
          </Layout.Section>
          
          <Layout.Section variant="oneThird">
            <Card>
              <BlockStack gap="400">
                <Text as="h3" variant="headingMd">Click-Through Rate</Text>
                <Text as="p" variant="headingXl">{analytics.clickThroughRate.toFixed(2)}%</Text>
              </BlockStack>
            </Card>
          </Layout.Section>
          
          <Layout.Section variant="oneThird">
            <Card>
              <BlockStack gap="400">
                <Text as="h3" variant="headingMd">Conversion Rate</Text>
                <Text as="p" variant="headingXl">{analytics.conversionRate.toFixed(2)}%</Text>
              </BlockStack>
            </Card>
          </Layout.Section>
        </Layout>

        {/* Daily Metrics Chart */}
        <Card>
          <BlockStack gap="400">
            <Text as="h3" variant="headingLg">Daily Performance</Text>
            <div style={{ height: '400px' }}>
              <ResponsiveContainer>
                <LineChart data={dailyMetricsData}>
                  <CartesianGrid strokeDasharray="3 3" stroke="#E5E7EB" />
                  <XAxis 
                    dataKey="date" 
                    stroke="#6B7280"
                    tick={{ fill: '#6B7280' }}
                  />
                  <YAxis 
                    stroke="#6B7280"
                    tick={{ fill: '#6B7280' }}
                  />
                  <Tooltip content={<CustomTooltip />} />
                  <Legend />
                  <Line type="monotone" dataKey="impressions" stroke="#7C3AED" name="Impressions" strokeWidth={2} />
                  <Line type="monotone" dataKey="clicks" stroke="#2563EB" name="Clicks" strokeWidth={2} />
                  <Line type="monotone" dataKey="purchases" stroke="#059669" name="Purchases" strokeWidth={2} />
                </LineChart>
              </ResponsiveContainer>
            </div>
          </BlockStack>
        </Card>

        {/* Top Performing Products */}
        <Card>
          <BlockStack gap="400">
            <Text as="h3" variant="headingLg">Top Performing Products</Text>
            <div style={{ height: '400px' }}>
              <ResponsiveContainer>
                <BarChart data={analytics.topPerformingProducts}>
                  <CartesianGrid strokeDasharray="3 3" stroke="#E5E7EB" />
                  <XAxis 
                    dataKey="productName" 
                    stroke="#6B7280"
                    tick={{ fill: '#6B7280' }}
                  />
                  <YAxis 
                    stroke="#6B7280"
                    tick={{ fill: '#6B7280' }}
                  />
                  <Tooltip content={<CustomTooltip />} />
                  <Legend />
                  <Bar dataKey="timesRecommended" fill="#7C3AED" name="Times Recommended" />
                  <Bar dataKey="timesClicked" fill="#2563EB" name="Times Clicked" />
                  <Bar dataKey="timesPurchased" fill="#059669" name="Times Purchased" />
                </BarChart>
              </ResponsiveContainer>
            </div>
          </BlockStack>
        </Card>
      </BlockStack>
    </Page>
  );
};

export default StoreAnalyticsPage;