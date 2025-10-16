# Foresight - AI-Powered Product Recommendation System for Shopify
This was my capstone project for my undergrad degree.
It is a full-stack Shopify application that uses Neural Collaborative Filtering (NCF) to provide intelligent product recommendations, helping merchants increase sales through personalized customer experiences.

## Overview

Foresight integrates seamlessly with Shopify stores to analyze customer purchase patterns and generate AI-driven product recommendations. The system leverages TensorFlow's NCF model to predict which products customers are most likely to purchase based on historical data.

### Key Features

- **AI-Powered Recommendations**: Neural Collaborative Filtering model for accurate product suggestions
- **Real-time Analytics**: Dashboard showing recommendation performance and conversion metrics
- **Shopify Integration**: Seamless OAuth authentication and data sync
- **Performance Optimized**: In-memory caching for fast response times
- **Scalable Architecture**: Microservices design with containerized deployment

## Architecture

### Technology Stack

**Frontend**
- Remix (React framework)
- Shopify Polaris (UI components)
- Shopify App Bridge
- TypeScript
- Prisma (session storage)

**Backend**
- .NET 8 Web API
- Entity Framework Core
- SQL Server
- Docker containers

**Machine Learning**
- Python 3.10
- TensorFlow 2.10
- scikit-learn
- pandas/numpy

### System Architecture

```
┌─────────────────┐
│  Shopify Store  │
└────────┬────────┘
         │
         ↓
┌─────────────────┐       ┌──────────────────┐
│  Remix Frontend │◄─────►│  .NET Backend    │
│  (Node.js)      │       │  (Web API)       │
└─────────────────┘       └────────┬─────────┘
                                   │
                          ┌────────┴────────┐
                          │                 │
                          ↓                 ↓
                   ┌─────────────┐   ┌─────────────┐
                   │  SQL Server │   │  TensorFlow │
                   │  Database   │   │  ML Engine  │
                   └─────────────┘   └─────────────┘
```

### Project Structure

```
foresight/
├── frontend/                       # Remix Shopify app
│   ├── app/
│   │   ├── routes/                 # Remix routes
│   │   ├── components/             # React components
│   │   └── shopify.server.ts       # Shopify authentication
│   ├── prisma/                     # Database schema
│   └── .env.example                # Environment template
│
├── backend/                        # .NET Web API
│   ├── ForesightAPIs/              # API controllers
│   ├── ForesightServices/          # Business logic
│   ├── ForesightDAL/               # Data access layer
│   │   └── Tensorflow/             # ML model scripts
│   ├── ForesightDomain/            # Domain models
│   ├── Foresight.sln
│   └── .env.example                # Environment template
│
├── LICENSE                         # MIT License
└── README.md                       # This file
```

## Machine Learning Model

The system uses a **Neural Collaborative Filtering (NCF)** approach for generating recommendations:

- **Embeddings**: Customer and product embeddings (32 dimensions)
- **Architecture**: Deep neural network with batch normalization and dropout
- **Training**: 20 epochs with early stopping and learning rate decay
- **Regularization**: L2 regularization to prevent overfitting
- **Metrics**: Binary cross-entropy loss, accuracy, and AUC

### Training Process

1. Collect customer purchase history from Shopify
2. Generate training data (customer-product interactions)
3. Train NCF model with positive/negative sampling
4. Evaluate model performance on validation set
5. Deploy trained model for inference

### Inference

Given a product ID, the system:
1. Loads the trained model
2. Predicts purchase probability for all customers
3. Aggregates scores across customers
4. Returns top N most relevant products

## Setup & Installation

### Prerequisites

- Node.js 18.20+ or 20.10+
- .NET 8 SDK
- Python 3.10+
- Docker & Docker Compose (optional)
- Shopify Partner account

### Frontend Setup

```bash
cd frontend

# Install dependencies
npm install

# Copy environment variables
cp .env.example .env
# Edit .env with your Shopify credentials

# Setup database
npm run setup

# Start development server
npm run dev
```

### Backend Setup

```bash
cd backend

# Copy environment variables
cp .env.example .env
# Edit .env with your configuration

# Restore dependencies
dotnet restore

# Run migrations
dotnet ef database update --project ForesightDAL --startup-project ForesightAPIs

# Start API
dotnet run --project ForesightAPIs
```

### Python ML Environment

```bash
# Install Python dependencies
pip install -r backend/requirements.txt
```

### Docker Setup (Alternative)

```bash
cd backend

# Update credentials in docker-compose.yml
# Start all services
docker-compose up -d
```

## Configuration

### Environment Variables

Create `.env` files based on `.env.example` templates:

**Frontend** (`frontend/.env`)
- `SHOPIFY_API_KEY`: Your Shopify app API key
- `SHOPIFY_API_SECRET`: Your Shopify app secret
- `SHOPIFY_APP_URL`: Public URL for your app
- `BACKEND_API_URL`: Backend API endpoint

**Backend** (`backend/.env`)
- `ConnectionStrings__DefaultConnection`: Database connection string
- `Shopify__ClientId`: Shopify client ID
- `Shopify__ClientSecret`: Shopify client secret

### Shopify App Configuration

Update `frontend/shopify.app.toml`:
- `client_id`: Your Shopify app client ID
- `application_url`: Your app's public URL
- `dev_store_url`: Your development store domain

## Usage

### 1. Install App on Shopify Store

- Navigate to your app URL
- Authorize the app with required scopes
- App will sync store data automatically

### 2. Collect Training Data

The system automatically collects:
- Customer information
- Order history
- Product catalog

### 3. Train ML Model

Trigger model training via the admin dashboard or API:

```bash
POST /api/ai/train
{
  "shopName": "your-store.myshopify.com"
}
```

### 4. Generate Recommendations

Request recommendations for a specific product:

```bash
POST /api/recommendation
{
  "shopName": "your-store.myshopify.com",
  "productId": "123456",
  "numberOfRecommendations": 10
}
```

### 5. View Analytics

Access the analytics dashboard to see:
- Recommendation impressions
- Click-through rates
- Conversion metrics
- Model performance

## API Documentation

### Key Endpoints

- `POST /api/recommendation` - Get product recommendations
- `POST /api/ai/train` - Train ML model
- `GET /api/store/{shopName}` - Get store information
- `POST /api/datacollection/collect` - Collect training data
- `GET /api/analytics` - Get recommendation analytics

## Deployment

### Azure Deployment

The project includes Azure Pipelines configuration for CI/CD:

1. Update `azure-pipelines.yml` with your resource names
2. Configure Azure Container Apps
3. Set up SQL Server database
4. Deploy via Azure DevOps


