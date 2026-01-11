export const environment = {
  production: false,

  // 🚀 GATEWAY-FIRST ARCHITECTURE
  // Development: ALL frontend requests go through API Gateway on port 5041
  gatewayUrl: 'http://localhost:5041',        // Base gateway URL for generated API clients
  apiUrl: 'http://localhost:5041',            // Base URL for manual HTTP calls (paths include /api)
  frontendUrl: 'http://localhost:4200',

  // Service endpoints through gateway
  endpoints: {
    // Authentication & Authorization
    auth: {
      login: '/auth/login',
      register: '/auth/register',
      logout: '/auth/logout',
      refresh: '/auth/refresh',
      changePassword: '/auth/change-password',
      forgotPassword: '/auth/forgot-password',
      resetPassword: '/auth/reset-password'
    },

    // User Management
    users: {
      profile: '/users/me',
      updateProfile: '/users/me',
      uploadAvatar: '/users/me/avatar',
      deleteAccount: '/users/me'
    },

    // File Operations
    files: {
      upload: '/files/upload',
      download: '/files/{id}',
      getUrl: '/files/{id}/url',
      delete: '/files/{id}'
    },

    // Leadsheet Management
    leadsheets: {
      list: '/leadsheets',
      get: '/leadsheets/{id}',
      create: '/leadsheets',
      update: '/leadsheets/{id}',
      delete: '/leadsheets/{id}',
      search: '/leadsheets/search'
    },

    // Payment Processing
    payments: {
      createIntent: '/payments/create-intent',
      confirm: '/payments/{id}/confirm',
      history: '/payments/history'
    },

    // Order Management
    orders: {
      create: '/orders',
      list: '/orders',
      get: '/orders/{id}',
      delivery: '/orders/{id}/delivery'
    }
  },

  // OAuth configuration (still through gateway)
  oauth: {
    clientId: 'lead-sheet-client',
    // For local development, authority is same as apiUrl (gateway handles routing)
    authority: 'http://localhost:5041',
    tokenEndpoint: '/connect/token',
    authorizationEndpoint: '/connect/authorize',
    redirectUri: 'http://localhost:4200/auth/callback',
    scope: 'openid profile userservice_api',
  },

  // Stripe public key (test mode - replace with your actual test key)
  stripePublicKey: 'pk_test_YOUR_STRIPE_PUBLIC_KEY_HERE',

  // Internal service ports (for reference - NOT used by frontend)
  internalServices: {
    userService: 5134,        // HTTP port (HTTPS: 5001)
    fileStorageService: 5240,
    leadService: 5085,
    paymentService: 5141,
    orderService: 5094,
    apiGateway: 5041
  },

  // Stripe publishable key (test mode)
  stripePublicKey: 'pk_test_51ShTuL0KeUOyEA3MLLvniqkkuvZoqtpbwCOHbyREBJD3NPSANmZCI7T0ZkTXaoubQFSXJbxM2uqkxJXNKTsunTrY00RTU8DWdR',
};
