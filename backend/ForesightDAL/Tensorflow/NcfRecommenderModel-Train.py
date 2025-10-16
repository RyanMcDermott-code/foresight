import tensorflow as tf
import pandas as pd
import numpy as np
from sklearn.preprocessing import LabelEncoder
import matplotlib.pyplot as plt
from pathlib import Path
import sys

EPOCHS = 20

class NCFModel(tf.keras.Model):
    def __init__(self, num_customers, num_products, embedding_size=32):  # Reduced embedding size
        super(NCFModel, self).__init__()
        
        # Add regularization to embeddings
        self.customer_embedding = tf.keras.layers.Embedding(
            num_customers, 
            embedding_size,
            embeddings_regularizer=tf.keras.regularizers.l2(1e-5)
        )
        self.product_embedding = tf.keras.layers.Embedding(
            num_products, 
            embedding_size,
            embeddings_regularizer=tf.keras.regularizers.l2(1e-5)
        )
        
        self.dropout1 = tf.keras.layers.Dropout(0.3)
        self.batch_norm1 = tf.keras.layers.BatchNormalization()
        
        self.dense_layers = [
            tf.keras.layers.Dense(
                64,  # Increased initial layer size
                activation='relu',
                kernel_regularizer=tf.keras.regularizers.l2(1e-5)
            ),
            tf.keras.layers.BatchNormalization(),
            tf.keras.layers.Dropout(0.4),
            
            tf.keras.layers.Dense(
                32,
                activation='relu',
                kernel_regularizer=tf.keras.regularizers.l2(1e-5)
            ),
            tf.keras.layers.BatchNormalization(),
            tf.keras.layers.Dropout(0.3),
            
            tf.keras.layers.Dense(1, activation='sigmoid')
        ]
        
    def call(self, inputs, training=False):
        customer_vector = self.customer_embedding(tf.cast(inputs[0], tf.int64))
        product_vector = self.product_embedding(tf.cast(inputs[1], tf.int64))
        
        # Apply dropout to embeddings during training
        if training:
            customer_vector = self.dropout1(customer_vector, training=training)
            product_vector = self.dropout1(product_vector, training=training)
            
        x = tf.keras.layers.Concatenate()([customer_vector, product_vector])
        x = self.batch_norm1(x, training=training)
        
        for layer in self.dense_layers:
            x = layer(x, training=training)
        return x

class ProductRecommender:
    def __init__(self, output_dir='models'):
        self.output_dir = Path(output_dir)
        self.output_dir.mkdir(parents=True, exist_ok=True)
        self.model = None
        self.customer_encoder = LabelEncoder()
        self.product_encoder = LabelEncoder()
    
    def prepare_data(self, df):
        self.customer_encoder.fit(df['CustomerID'].unique())
        self.product_encoder.fit(df['ProductID'].unique())
        customers = self.customer_encoder.transform(df['CustomerID']).astype(np.int64)
        products = self.product_encoder.transform(df['ProductID']).astype(np.int64)
        target = df['Purchased'].values
        return customers, products, target
        
    def train(self, data_path, epochs=EPOCHS, batch_size=128):  # Increased batch size
        df = pd.read_csv(data_path)
        customers, products, target = self.prepare_data(df)
        
        # Split data into train and validation sets
        indices = np.random.permutation(len(customers))
        split_idx = int(len(indices) * 0.8)  # 80-20 split
        train_idx, val_idx = indices[:split_idx], indices[split_idx:]
        
        train_customers, val_customers = customers[train_idx], customers[val_idx]
        train_products, val_products = products[train_idx], products[val_idx]
        train_target, val_target = target[train_idx], target[val_idx]
        
        self.model = NCFModel(
            len(self.customer_encoder.classes_),
            len(self.product_encoder.classes_)
        )
        
        # Use learning rate schedule
        initial_learning_rate = 0.001
        decay_steps = 1000
        decay_rate = 0.9
        lr_schedule = tf.keras.optimizers.schedules.ExponentialDecay(
            initial_learning_rate, decay_steps, decay_rate
        )
        
        self.model.compile(
            optimizer=tf.keras.optimizers.Adam(learning_rate=lr_schedule),
            loss='binary_crossentropy',
            metrics=['accuracy', tf.keras.metrics.AUC()]
        )
        
        # Add early stopping
        early_stopping = tf.keras.callbacks.EarlyStopping(
            monitor='val_loss',
            patience=3,
            restore_best_weights=True
        )
        
        # Add model checkpoint
        model_checkpoint = tf.keras.callbacks.ModelCheckpoint(
            self.output_dir / 'best_model',
            monitor='val_loss',
            save_best_only=True
        )
        
        history = self.model.fit(
            [train_customers, train_products],
            train_target,
            epochs=epochs,
            batch_size=batch_size,
            validation_data=([val_customers, val_products], val_target),
            callbacks=[early_stopping, model_checkpoint]
        )
        
        self.model.save(self.output_dir / 'model')
        np.save(self.output_dir / 'customer_encoder.npy', self.customer_encoder.classes_)
        np.save(self.output_dir / 'product_encoder.npy', self.product_encoder.classes_)
        self.plot_training(history)
        
    def plot_training(self, history):
        metrics = ['loss', 'accuracy', 'auc']
        fig, axes = plt.subplots(1, 3, figsize=(15, 4))
        
        for idx, metric in enumerate(metrics):
            axes[idx].plot(history.history[metric], label='Train')
            axes[idx].plot(history.history[f'val_{metric}'], label='Validation')
            axes[idx].set_title(f'Model {metric.capitalize()}')
            axes[idx].set_xlabel('Epoch')
            axes[idx].set_ylabel(metric.capitalize())
            axes[idx].legend()
            
        plt.tight_layout()
        plt.savefig(self.output_dir / 'training_history.png')
        plt.close()

def train_pipeline(data_path, output_dir='models'):
    recommender = ProductRecommender(output_dir)
    recommender.train(data_path, epochs=EPOCHS, batch_size=64)

modelDataFilePath = sys.argv[1]
trainingDataFile = sys.argv[2]

train_pipeline(trainingDataFile, modelDataFilePath)