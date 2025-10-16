import tensorflow as tf
import numpy as np
from sklearn.preprocessing import LabelEncoder
from pathlib import Path
import sys
import json

class ProductRecommendationPredictor:
    def __init__(self, output_dir='models'):
        self.output_dir = Path(output_dir)
        self.output_dir.mkdir(parents=True, exist_ok=True)
        self.model = None
        self.customer_encoder = LabelEncoder()
        self.product_encoder = LabelEncoder()
        
    def load_model(self):
        if self.model is None:
            self.model = tf.keras.models.load_model(self.output_dir / 'model')
            self.customer_encoder.classes_ = np.load(self.output_dir / 'customer_encoder.npy', allow_pickle=True)
            self.product_encoder.classes_ = np.load(self.output_dir / 'product_encoder.npy', allow_pickle=True)
        
    def get_recommendations(self, product_id, top_n=10):
        self.load_model()
            
        product_encoded = self.product_encoder.transform([product_id]).astype(np.int64)[0]
        
        all_customers = np.arange(len(self.customer_encoder.classes_), dtype=np.int64)
        all_products = np.arange(len(self.product_encoder.classes_), dtype=np.int64)
        products_to_compare = np.setdiff1d(all_products, [product_encoded])
        
        num_customers = len(all_customers)
        num_products = len(products_to_compare)
        
        customers_matrix = np.tile(all_customers, (num_products, 1)).flatten()
        products_matrix = np.repeat(products_to_compare, num_customers)
        
        predictions = self.model.predict(
            [customers_matrix, products_matrix],
            batch_size=1024,
            verbose=0
        )
        
        product_means = predictions.reshape(num_products, num_customers).mean(axis=1)
        
        top_indices = np.argsort(product_means)[-top_n:][::-1]
        top_products = products_to_compare[top_indices]
        top_scores = product_means[top_indices]
        
        recommendations = []
        for prod, score in zip(top_products, top_scores):
            orig_id = self.product_encoder.inverse_transform([prod])[0]
            recommendations.append({
                'product_id': orig_id,
                'probability': float(score)
            })
            
        return recommendations

def prediction_pipeline(product_id, output_dir='models', top_n=10):
    predictor = ProductRecommendationPredictor(output_dir)
    recommendations = predictor.get_recommendations(product_id, top_n=top_n)
    return recommendations

if __name__ == "__main__":
    modelDataFilePath = sys.argv[1]
    trainingDataFile = sys.argv[2] 
    productID = sys.argv[3]

    top_recommendations = prediction_pipeline(productID, modelDataFilePath, top_n=10)

    output = [
        {
            "rank": int(idx),
            "productid": int(rec["product_id"]),
            "purchaseprob": round(float(rec["probability"]), 4)
        }
        for idx, rec in enumerate(top_recommendations, 1)
    ]

    print(json.dumps(output, indent=4))