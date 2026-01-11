export const environment = {
  production: false,
  // Docker: ALL requests go through API Gateway on port 8000
  apiUrl: 'http://localhost:8000/api',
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
    // For Docker, authority is same as apiUrl base (gateway handles routing)
    authority: 'http://localhost:8000',
    tokenEndpoint: '/connect/token',
    authorizationEndpoint: '/connect/authorize',
    redirectUri: 'http://localhost:4200/auth/callback',
    scope: 'openid profile userservice_api',
  },
};
