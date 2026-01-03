export const environment = {
  production: true,
  // Azure API Management (APIM) - public HTTPS gateway
  // Note: Do NOT include /api suffix - generated clients add /api prefix to paths
  apiUrl: 'https://apim-leadsheet-dev.azure-api.net',
  frontendUrl: 'https://stleadsheetdev.z11.web.core.windows.net',
  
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
    // OpenID Connect endpoints via APIM
    authority: 'https://apim-leadsheet-dev.azure-api.net',
    // Discovery endpoint: /openid-discovery/openid-configuration (APIM path limitation prevents .well-known)
    discoveryDocumentPath: '/openid-discovery/openid-configuration',
    // Direct endpoint paths via APIM
    tokenEndpoint: '/connect/token',
    authorizationEndpoint: '/connect/authorize',
    userinfoEndpoint: '/connect/userinfo',
    endSessionEndpoint: '/connect/logout',
    redirectUri: 'https://stleadsheetdev.z11.web.core.windows.net/auth/callback',
    scope: 'openid profile userservice_api',
  },
  
  stripePublicKey: 'pk_test_51ShTuL0KeUOyEA3MLLvniqkkuvZoqtpbwCOHbyREBJD3NPSANmZCI7T0ZkTXaoubQFSXJbxM2uqkxJXNKTsunTrY00RTU8DWdR'
};
