import { useState } from "react";
import { useLoaderData } from "@remix-run/react";
import { Page, Card, Text, BlockStack, Tabs, Banner } from "@shopify/polaris";
import { TitleBar } from "@shopify/app-bridge-react";
import { 
  LineChart, 
  Line, 
  XAxis, 
  YAxis, 
  CartesianGrid, 
  Tooltip, 
  Legend,
  ResponsiveContainer 
} from "recharts";
import { json } from "@remix-run/node";
import type { LoaderFunction } from "@remix-run/node";
import { authenticate } from "../shopify.server";

type EpochMetric = {
  epoch: number;
  loss: number;
  purchaseOutputAccuracy: number;
};

type MetricsData = {
  epochMetrics: EpochMetric[];
};

type LoaderData = {
  metrics: {
    isSuccessful: boolean;
    message: string;
    data: MetricsData;
  };
  error?: string;
};

export const loader: LoaderFunction = async ({ request }) => {
  try {
    const { session } = await authenticate.admin(request);
    const shop = session.shop;
    const apiUrl = process.env.BACKEND_API_URL;
    const apiKey = process.env.API_SECRET_KEY;

    if (!apiUrl || !apiKey) {
      throw new Error('Missing required environment variables');
    }

    const url = `${apiUrl}/api/Store/training-graph/${shop}`;
    const response = await fetch(url, {
      headers: {
        'Authorization': `Bearer ${apiKey}`,
      },
    });

    if (!response.ok) {
      const errorText = await response.text();
      throw new Error(`API responded with status ${response.status}: ${errorText}`);
    }

    const responseData = await response.json();

    if (!responseData) {
      throw new Error('No data received from API');
    }

    return json({ metrics: responseData });
  } catch (error) {
    console.error('Loader error:', error);
    return json({ 
      error: error instanceof Error ? error.message : "Failed to fetch training metrics" 
    });
  }
};

const CustomTooltip = ({ active, payload, label }: any) => {
  if (active && payload && payload.length) {
    return (
      <div className="bg-white p-4 shadow-lg rounded-lg border border-gray-200">
        <p className="font-medium text-gray-900">Epoch {label}</p>
        {payload.map((entry: any, index: number) => (
          <p key={index} className="text-sm" style={{ color: entry.color }}>
            {`${entry.name}: ${entry.value.toFixed(4)}${entry.name.includes('Accuracy') ? '%' : ''}`}
          </p>
        ))}
      </div>
    );
  }
  return null;
};

const TrainingMetricsPage = () => {
  const loaderData = useLoaderData<LoaderData>();
  const [selected, setSelected] = useState(0);
  const metrics = loaderData?.metrics?.data;
  const error = loaderData?.error;

  const tabs = [
    {
      id: 'loss-metrics',
      content: 'Loss Metrics',
      accessibilityLabel: 'Loss metrics',
      panelID: 'loss-metrics-content',
    },
    {
      id: 'accuracy-metrics',
      content: 'Accuracy Metrics',
      accessibilityLabel: 'Accuracy metrics',
      panelID: 'accuracy-metrics-content',
    },
  ];

  const renderLossChart = () => {
    if (!metrics?.epochMetrics?.length) return null;

    return (
      <Card>
        <BlockStack gap="400">
          <Text as="h3" variant="headingLg">Training Loss</Text>
          <div className="bg-white p-6 rounded-lg">
            <div style={{ width: '100%', height: '500px' }}>
              <ResponsiveContainer>
                <LineChart 
                  data={metrics.epochMetrics}
                  margin={{ top: 20, right: 30, left: 20, bottom: 20 }}
                >
                  <CartesianGrid strokeDasharray="3 3" stroke="#E5E7EB" />
                  <XAxis 
                    dataKey="epoch" 
                    stroke="#6B7280"
                    tick={{ fill: '#6B7280' }}
                    tickLine={{ stroke: '#6B7280' }}
                  />
                  <YAxis 
                    stroke="#6B7280"
                    tick={{ fill: '#6B7280' }}
                    tickLine={{ stroke: '#6B7280' }}
                  />
                  <Tooltip content={<CustomTooltip />} />
                  <Legend 
                    wrapperStyle={{ paddingTop: '20px' }}
                    iconType="circle"
                  />
                  <Line 
                    type="monotone" 
                    dataKey="loss" 
                    stroke="#7C3AED" 
                    name="Training Loss" 
                    strokeWidth={2} 
                    dot={false} 
                  />
                </LineChart>
              </ResponsiveContainer>
            </div>
            <div className="mt-6 p-4 bg-gray-50 rounded-lg">
              <BlockStack gap="200">
                <Text as="h4" variant="headingMd">What is Training Loss?</Text>
                <Text as="p" variant="bodyMd" tone="subdued">
                  Training loss shows how well our AI model is learning to understand your store's data. Think of it like a score card - the lower the number, the better the model is performing.
                </Text>
                <Text as="p" variant="bodyMd" tone="subdued">
                  When you see the line trending downward, it means the model is improving its understanding of your customers' shopping patterns. This helps it make more accurate predictions about which products your customers are likely to purchase.
                </Text>
              </BlockStack>
            </div>
          </div>
        </BlockStack>
      </Card>
    );
  };

  const renderAccuracyChart = () => {
    if (!metrics?.epochMetrics?.length) return null;

    const formattedData = metrics.epochMetrics.map(metric => ({
      ...metric,
      purchaseOutputAccuracy: metric.purchaseOutputAccuracy * 100
    }));

    return (
      <Card>
        <BlockStack gap="400">
          <Text as="h3" variant="headingLg">Training Accuracy</Text>
          <div className="bg-white p-6 rounded-lg">
            <div style={{ width: '100%', height: '500px' }}>
              <ResponsiveContainer>
                <LineChart 
                  data={formattedData}
                  margin={{ top: 20, right: 30, left: 20, bottom: 20 }}
                >
                  <CartesianGrid strokeDasharray="3 3" stroke="#E5E7EB" />
                  <XAxis 
                    dataKey="epoch" 
                    stroke="#6B7280"
                    tick={{ fill: '#6B7280' }}
                    tickLine={{ stroke: '#6B7280' }}
                  />
                  <YAxis 
                    domain={[0, 100]}
                    stroke="#6B7280"
                    tick={{ fill: '#6B7280' }}
                    tickLine={{ stroke: '#6B7280' }}
                    tickFormatter={(value) => `${value}%`}
                  />
                  <Tooltip content={<CustomTooltip />} />
                  <Legend 
                    wrapperStyle={{ paddingTop: '20px' }}
                    iconType="circle"
                  />
                  <Line 
                    type="monotone" 
                    dataKey="purchaseOutputAccuracy" 
                    stroke="#059669" 
                    name="Training Accuracy" 
                    strokeWidth={2} 
                    dot={false} 
                  />
                </LineChart>
              </ResponsiveContainer>
            </div>
            <div className="mt-6 p-4 bg-gray-50 rounded-lg">
              <BlockStack gap="200">
                <Text as="h4" variant="headingMd">What is Training Accuracy?</Text>
                <Text as="p" variant="bodyMd" tone="subdued">
                  Training accuracy shows the percentage of correct predictions our AI model makes during training. The higher this percentage, the better the model is at predicting customer behavior.
                </Text>
                <Text as="p" variant="bodyMd" tone="subdued">
                  For example, if the accuracy is 85%, it means the model correctly predicts customer purchasing behavior 85% of the time. As this number increases, you can expect more reliable product recommendations for your customers.
                </Text>
              </BlockStack>
            </div>
          </div>
        </BlockStack>
      </Card>
    );
  };

  if (error) {
    return (
      <Page>
        <TitleBar title="Model Training Metrics" />
        <Banner tone="critical">
          <p>Failed to load training metrics: {error}</p>
        </Banner>
      </Page>
    );
  }

  if (!metrics) {
    return (
      <Page>
        <TitleBar title="Model Training Metrics" />
        <Card>
          <BlockStack gap="400">
            <Text as="p" variant="bodyMd">Loading training metrics...</Text>
          </BlockStack>
        </Card>
      </Page>
    );
  }

  return (
    <Page fullWidth>
      <TitleBar title="Model Training Metrics" />
      <BlockStack gap="500">
        <Card>
          <Tabs tabs={tabs} selected={selected} onSelect={setSelected} fitted />
          <div className="p-6">
            {selected === 0 && renderLossChart()}
            {selected === 1 && renderAccuracyChart()}
          </div>
        </Card>
      </BlockStack>
    </Page>
  );
};

export default TrainingMetricsPage;