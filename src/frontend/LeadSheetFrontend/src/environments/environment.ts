export const environment = {
  production: false,
  // Development: ALL requests go through API Gateway on port 5041
  gatewayUrl: 'http://localhost:5041',        // Base gateway URL for generated API clients
  apiUrl: 'http://localhost:5041',            // Base URL for manual HTTP calls (paths include /api)
  frontendUrl: 'http://localhost:4200',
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
    redirectUri: 'http://localhost:4200/auth/callback',
    scope: 'openid profile userservice_api files_api',
  },
  // Stripe public key (test mode - replace with your actual test key)
  stripePublicKey: 'pk_test_YOUR_STRIPE_PUBLIC_KEY_HERE',
};
