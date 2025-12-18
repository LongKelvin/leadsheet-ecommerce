import { ApplicationConfig, importProvidersFrom, provideZoneChangeDetection, APP_INITIALIZER } from '@angular/core';
import { provideRouter } from '@angular/router';
import { provideAnimationsAsync } from '@angular/platform-browser/animations/async';

import { routes } from './app.routes';
import { provideClientHydration, withEventReplay } from '@angular/platform-browser';
import { AuthApiClient, API_BASE_URL as AUTH_API_BASE_URL } from './api/auth-client';
import { UserApiClient, API_BASE_URL as USER_API_BASE_URL } from './api/user-client';
import { LeadSheetsApiClient, API_BASE_URL as LEADSHEET_API_BASE_URL } from './api/leadsheet-client';
import { PublicLeadSheetsApiClient, API_BASE_URL as PUBLIC_LEADSHEET_API_BASE_URL } from './api/public-leadsheet-client';
import { OrdersApiClient, API_BASE_URL as ORDER_API_BASE_URL } from './api/order-client';
import {
  GenresApiClient,
  MusicalKeysApiClient,
  MusiciansApiClient,
  CurrenciesApiClient,
  API_BASE_URL as REFERENCE_DATA_API_BASE_URL
} from './api/reference-data-client';

import { provideHttpClient, withFetch, withInterceptors } from '@angular/common/http';
import { ReactiveFormsModule } from '@angular/forms';
import { environment } from '../environments/environment';
import { authInterceptor } from './core/interceptors/auth.interceptor';
import { initializeTokenMonitoring } from './core/initializers/token-monitor.initializer';

export const appConfig: ApplicationConfig = {
  providers: [
    provideZoneChangeDetection({ eventCoalescing: true }),
    provideRouter(routes),
    provideClientHydration(withEventReplay()),
    provideAnimationsAsync(), // Enable animations
    provideHttpClient(withFetch(), withInterceptors([authInterceptor])),
    importProvidersFrom(ReactiveFormsModule),

    // Initialize token monitoring system
    {
      provide: APP_INITIALIZER,
      useFactory: initializeTokenMonitoring,
      multi: true
    },

    // Configure API clients to use Gateway URLs
    AuthApiClient,
    { provide: AUTH_API_BASE_URL, useValue: environment.apiUrl },

    UserApiClient,
    { provide: USER_API_BASE_URL, useValue: environment.apiUrl },

    LeadSheetsApiClient,
    { provide: LEADSHEET_API_BASE_URL, useValue: environment.apiUrl },

    // Public LeadSheets API client (no auth required)
    PublicLeadSheetsApiClient,
    { provide: PUBLIC_LEADSHEET_API_BASE_URL, useValue: environment.apiUrl },

    // Orders API client
    OrdersApiClient,
    { provide: ORDER_API_BASE_URL, useValue: environment.apiUrl },

    // Reference Data API clients
    GenresApiClient,
    MusicalKeysApiClient,
    MusiciansApiClient,
    CurrenciesApiClient,
    { provide: REFERENCE_DATA_API_BASE_URL, useValue: environment.apiUrl },
  ]
};
