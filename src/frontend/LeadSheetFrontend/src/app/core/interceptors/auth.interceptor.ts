import { Injectable, inject } from '@angular/core';
import {
  HttpRequest,
  HttpHandler,
  HttpEvent,
  HttpInterceptor,
  HttpErrorResponse,
  HttpInterceptorFn,
  HttpHandlerFn,
} from '@angular/common/http';
import { Observable, throwError, BehaviorSubject } from 'rxjs';
import { catchError, filter, take, switchMap } from 'rxjs/operators';
import { AuthService } from '../services/auth.service';
import { Router } from '@angular/router';
import { TokenResponse } from '../models/auth.models';

// Global refresh state to prevent multiple refresh attempts
let isRefreshing = false;
let refreshTokenSubject: BehaviorSubject<string | null> = new BehaviorSubject<string | null>(null);

// Functional interceptor for Angular 15+ standalone apps
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const authService = inject(AuthService);
  const router = inject(Router);

  // Skip auth header for login/token endpoints
  if (req.url.includes('/connect/token') || req.url.includes('/auth/login')) {
    return next(req);
  }

  // Get the current JWT token
  const token = authService.getToken();

  // Clone the request and add the Authorization header if token exists
  let authRequest = req;
  if (token) {
    authRequest = addToken(req, token);
  }

  // Handle the request and catch 401 errors
  return next(authRequest).pipe(
    catchError((error: HttpErrorResponse) => {
      if (error.status === 401 && !authRequest.url.includes('/connect/token')) {
        return handle401Error(authRequest, next, authService, router);
      }
      return throwError(() => error);
    })
  );
};

// Helper function to add token to request
function addToken(request: HttpRequest<any>, token: string): HttpRequest<any> {
  return request.clone({
    setHeaders: {
      Authorization: `Bearer ${token}`,
    },
  });
}

// Handle 401 errors with automatic token refresh
function handle401Error(
  request: HttpRequest<any>,
  next: HttpHandlerFn,
  authService: AuthService,
  router: Router
): Observable<HttpEvent<any>> {
  if (!isRefreshing) {
    isRefreshing = true;
    refreshTokenSubject.next(null);

    console.log('🔄 Attempting automatic token refresh...');
    
    return authService.refreshToken().pipe(
      switchMap((response: TokenResponse): Observable<HttpEvent<any>> => {
        isRefreshing = false;
        refreshTokenSubject.next(response.access_token);
        console.log('✅ Token refresh successful');
        
        // Retry the original request with new token
        return next(addToken(request, response.access_token));
      }),
      catchError((err): Observable<never> => {
        isRefreshing = false;
        console.log('❌ Token refresh failed, logging out...');
        authService.logout();
        router.navigate(['/auth/login']);
        return throwError(() => err);
      })
    );
  } else {
    // Wait for the refresh to complete
    return refreshTokenSubject.pipe(
      filter(token => token !== null),
      take(1),
      switchMap(token => next(addToken(request, token as string)))
    );
  }
}

// Keep the class-based interceptor for compatibility if needed
@Injectable()
export class AuthInterceptor implements HttpInterceptor {
  constructor(private authService: AuthService, private router: Router) {}

  intercept(
    request: HttpRequest<unknown>,
    next: HttpHandler
  ): Observable<HttpEvent<unknown>> {
    // Get the current JWT token
    const token = this.authService.getToken();

    // Debug logging
    console.log('AuthInterceptor - Request URL:', request.url);
    console.log('AuthInterceptor - Token retrieved:', token ? 'YES' : 'NO');
    console.log('AuthInterceptor - Token value:', token);

    // Clone the request and add the Authorization header if token exists
    let authRequest = request;
    if (token) {
      authRequest = request.clone({
        setHeaders: {
          Authorization: `Bearer ${token}`,
        },
      });
      console.log('AuthInterceptor - Authorization header added');
    } else {
      console.log('AuthInterceptor - No token found, request will be sent without authorization');
    }

    // Handle the request and catch 401 errors
    return next.handle(authRequest).pipe(
      catchError((error: HttpErrorResponse) => {
        if (error.status === 401) {
          // Token is invalid or expired
          console.log('Authentication failed, redirecting to login...');
          this.authService.logout();
          this.router.navigate(['/auth/login']);
        }
        return throwError(() => error);
      })
    );
  }
}
