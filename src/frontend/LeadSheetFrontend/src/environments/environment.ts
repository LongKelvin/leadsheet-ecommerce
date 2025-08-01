export const environment = {
  production: false,
  // ALL requests go through API Gateway - no direct service calls
  apiUrl: 'http://localhost:5041/api',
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
    scope: 'openid profile userservice_api',
  },
};
