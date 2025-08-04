export const environment = {
  production: true,
  // Production: ALL requests through API Gateway (no port, behind load balancer)
  apiUrl: 'https://api.leadsheet.com/api',
  frontendUrl: 'https://app.leadsheet.com',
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
    redirectUri: 'https://app.leadsheet.com/auth/callback',
    scope: 'openid profile userservice_api',
  },
};
