/**
 * API Configuration Providers
 *
 * Provides proper base URLs for generated NSwag API clients to route through API Gateway
 */
import { Provider } from '@angular/core';
import { environment } from '../../environments/environment';
import { API_BASE_URL as USER_API_BASE_URL } from './user-client';
import { API_BASE_URL as LEADSHEET_API_BASE_URL } from './leadsheet-client';
import { API_BASE_URL as ORDER_API_BASE_URL } from './order-client';

/**
 * Configure all API clients to use the gateway URL
 * All requests route through API Gateway which handles service routing
 */
export const apiConfigProviders: Provider[] = [
  // UserService API - routes through gateway /api/users
  {
    provide: USER_API_BASE_URL,
    useValue: environment.gatewayUrl
  },

  // LeadSheetService API - routes through gateway /api/leadsheets
  {
    provide: LEADSHEET_API_BASE_URL,
    useValue: environment.gatewayUrl
  },

  // OrderService API - routes through gateway /api/orders
  {
    provide: ORDER_API_BASE_URL,
    useValue: environment.gatewayUrl
  }
];
