/**
 * Frontend Order Models
 *
 * Note: CreateOrderRequest and OrderDto are now imported from the generated API client (order-client.ts).
 * Import them directly from '../../api/order-client' when needed.
 * This file only contains frontend-specific models like CartItem.
 */

// Cart item for local state management (not sent to backend)
export interface CartItem {
  leadsheetId: string;
  title: string;
  composer: string;
  price: number;
  currency: string;
  licenseType: string;
  thumbnailUrl?: string;
}
