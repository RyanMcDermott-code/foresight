console.log('Product carousel script loaded');

class ProductCarousel {
  constructor() {
    this.container = document.querySelector('[data-component="ProductRecommendations"]');
    this.backendUrl = window.SHOPIFY_APP_URL || 'http://localhost:8080';
    this.currentIndex = 0;
    this.itemsPerView = 4;
    this.cache = new Map();
    
    if (this.container) {
      this.init();
      this.setupIntersectionObserver();
    }
  }

  setupIntersectionObserver() {
    const options = {
      root: null,
      rootMargin: '50px',
      threshold: 0.1
    };

    const observer = new IntersectionObserver((entries) => {
      entries.forEach(entry => {
        if (entry.isIntersecting) {
          this.prefetchRecommendations();
          observer.unobserve(entry.target);
        }
      });
    }, options);

    observer.observe(this.container);
  }

  async prefetchRecommendations() {
    const shopDomain = this.container.getAttribute('data-shop-domain');
    const productId = this.container.getAttribute('data-product-id');
    
    if (!shopDomain || !productId) return;
    
    const cacheKey = `${shopDomain}:${productId}`;
    if (this.cache.has(cacheKey)) return;

    try {
      const response = await fetch(`${this.backendUrl}/api/recommendation`, {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json'
        },
        body: JSON.stringify({
          shopName: shopDomain,
          productId: productId,
          numberOfRecommendations: parseInt(this.container.getAttribute('data-num-recommendations') || '5')
        })
      });

      const data = await response.json();
      if (data.isSuccessful && data.data?.products?.length) {
        this.cache.set(cacheKey, data.data.products);
        this.preloadImages(data.data.products);
      }
    } catch (error) {
      console.warn('Failed to prefetch recommendations:', error);
    }
  }

  preloadImages(products) {
    products.forEach(product => {
      if (product.imageUrl) {
        const img = new Image();
        img.src = product.imageUrl;
      }
    });
  }

  async init() {
    try {
      const shopDomain = this.container.getAttribute('data-shop-domain');
      const productId = this.container.getAttribute('data-product-id');

      if (!shopDomain) {
        throw new Error('Shop domain is required');
      }

      this.renderLoading(true);

      // Check cache first
      const cacheKey = `${shopDomain}:${productId}`;
      if (this.cache.has(cacheKey)) {
        this.products = this.cache.get(cacheKey);
        this.renderCarousel();
        this.renderLoading(false);
        return;
      }

      // Try to get personalized recommendations
      if (productId) {
        const data = await this.fetchRecommendations(shopDomain, productId);
        if (data.isSuccessful && data.data?.products?.length) {
          this.cache.set(cacheKey, data.data.products);
          this.products = data.data.products;
          this.renderCarousel();
          return;
        }
      }

      // Fallback to embedded products
      const fallbackData = this.getFallbackProducts();
      if (fallbackData?.products?.length) {
        this.products = fallbackData.products;
        this.renderCarousel();
      } else {
        this.renderEmpty();
      }
    } catch (error) {
      console.error('Error:', error);
      this.renderError(error.message);
    } finally {
      this.renderLoading(false);
    }
  }

  async fetchRecommendations(shopDomain, productId) {
    const response = await fetch(`${this.backendUrl}/api/recommendation`, {
      method: 'POST',
      headers: {
        'Content-Type': 'application/json'
      },
      body: JSON.stringify({
        shopName: shopDomain,
        productId: productId,
        numberOfRecommendations: parseInt(this.container.getAttribute('data-num-recommendations') || '5')
      })
    });
    
    return await response.json();
  }
  
  getFallbackProducts() {
    const fallbackScript = this.container.querySelector('[data-fallback-products]');
    if (!fallbackScript) return null;

    try {
      return JSON.parse(fallbackScript.textContent);
    } catch (error) {
      console.error('Error parsing fallback products:', error);
      return null;
    }
  }

  renderCarousel() {
    const html = `
      <div class="recommendations-carousel">
        <button class="carousel-button prev" ${this.currentIndex === 0 ? 'disabled' : ''}>←</button>
        <div class="recommendations-container">
          <div class="recommendations-grid" style="transform: translateX(-${this.currentIndex * (100 / this.itemsPerView)}%)">
            ${this.products.map(product => `
              <div class="recommendation-item">
                <img src="${product.imageUrl || '/api/placeholder/300/300'}" alt="${product.title}">
                <h3>${product.title}</h3>
                <p>$${product.price.toFixed(2)}</p>
                <a href="/products/${product.handle}" class="view-product">View Product</a>
              </div>
            `).join('')}
          </div>
        </div>
        <button class="carousel-button next" ${this.currentIndex >= this.products.length - this.itemsPerView ? 'disabled' : ''}>→</button>
      </div>
    `;

    this.container.innerHTML = html;
    this.setupCarouselControls();
    this.updateResponsiveItemsPerView();
  }

  updateResponsiveItemsPerView() {
    if (window.innerWidth <= 480) {
      this.itemsPerView = 1;
    } else if (window.innerWidth <= 768) {
      this.itemsPerView = 2;
    } else if (window.innerWidth <= 1200) {
      this.itemsPerView = 3;
    } else {
      this.itemsPerView = 4;
    }
    this.updateCarouselPosition();
  }

  setupCarouselControls() {
    const prevButton = this.container.querySelector('.carousel-button.prev');
    const nextButton = this.container.querySelector('.carousel-button.next');

    prevButton?.addEventListener('click', () => this.navigate(-1));
    nextButton?.addEventListener('click', () => this.navigate(1));

    // Update items per view on window resize
    window.addEventListener('resize', () => {
      this.updateResponsiveItemsPerView();
    });
  }

  navigate(direction) {
    const newIndex = this.currentIndex + (direction * this.itemsPerView);
    if (newIndex < 0 || newIndex >= this.products.length) return;
    
    this.currentIndex = Math.max(0, Math.min(newIndex, this.products.length - this.itemsPerView));
    this.updateCarouselPosition();
  }

  updateCarouselPosition() {
    const grid = this.container.querySelector('.recommendations-grid');
    if (grid) {
      grid.style.transform = `translateX(-${this.currentIndex * (100 / this.itemsPerView)}%)`;
      
      // Update button states
      const prevButton = this.container.querySelector('.carousel-button.prev');
      const nextButton = this.container.querySelector('.carousel-button.next');
      
      if (prevButton) prevButton.disabled = this.currentIndex === 0;
      if (nextButton) nextButton.disabled = this.currentIndex >= this.products.length - this.itemsPerView;
    }
  }

  renderLoading(isLoading) {
    if (isLoading) {
      this.container.innerHTML = '<div class="recommendations-loading">Loading...</div>';
    }
  }

  renderError(message) {
    this.container.innerHTML = `
      <div class="recommendations-error">
        <p>Error: ${message}</p>
      </div>
    `;
  }

  renderEmpty() {
    this.container.innerHTML = `
      <div class="recommendations-empty">
        <p>No products available</p>
      </div>
    `;
  }
}

// Initialize when DOM is ready
if (document.readyState === 'loading') {
  document.addEventListener('DOMContentLoaded', () => new ProductCarousel());
} else {
  new ProductCarousel();
}