export const environment = {
  production: true,
  // Production: ALL requests through API Gateway (no port, behind load balancer)
  gatewayUrl: 'https://api.leadsheet.com',        // Base gateway URL for generated API clients
  apiUrl: 'https://api.leadsheet.com',            // Base URL for manual HTTP calls (paths include /api)
  frontendUrl: 'https://stleadsheetdev.z11.web.core.windows.net/',
  // Gateway endpoints for all services
  endpoints: {
    auth: '/auth',
    users: '/users',
    files: '/files',
    leadsheets: '/leadsheets',
    payments: '/payments',
    orders: '/orders'
  },
  oauth: {
    clientId: 'lead-sheet-client',
    // Production: authority is the production API gateway/APIM
    authority: 'https://api.leadsheet.com',
    tokenEndpoint: '/connect/token',
    authorizationEndpoint: '/connect/authorize',
    redirectUri: 'https://app.leadsheet.com/auth/callback',
    scope: 'openid profile userservice_api files_api',
  },
  // Stripe public key (live mode - replace with your actual live key)
  stripePublicKey: 'pk_live_YOUR_STRIPE_PUBLIC_KEY_HERE',
};
