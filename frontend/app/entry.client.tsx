// app/entry.client.tsx
import { RemixBrowser } from "@remix-run/react";
import { startTransition, StrictMode } from "react";
import { hydrateRoot } from "react-dom/client";
import { ProductRecommendations } from "./components/ProductRecommendations";

function hydrateMountPoint() {
  startTransition(() => {
    hydrateRoot(
      document,
      <StrictMode>
        <RemixBrowser />
      </StrictMode>
    );
  });
}

function mountComponents() {
  const containers = document.querySelectorAll<HTMLElement>('[data-component="ProductRecommendations"]');
  console.log('Found recommendation containers:', containers.length);
  
  containers.forEach(container => {
    const root = document.createElement('div');
    container.appendChild(root);
    
    hydrateRoot(root, 
      <StrictMode>
        <ProductRecommendations />
      </StrictMode>
    );
  });
}

if (document.readyState === "loading") {
  document.addEventListener("DOMContentLoaded", () => {
    hydrateMountPoint();
    mountComponents();
  });
} else {
  hydrateMountPoint();
  mountComponents();
}