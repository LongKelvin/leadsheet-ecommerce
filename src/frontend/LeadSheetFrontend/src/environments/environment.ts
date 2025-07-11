export const environment = {
  production: false,
  apiUrl: 'https://localhost:5001',
  frontendUrl: 'http://localhost:4200',
  oauth: {
    clientId: 'lead-sheet-client',
    redirectUri: 'http://localhost:4200/auth/callback',
    scope: 'openid profile userservice_api',
  },
};
