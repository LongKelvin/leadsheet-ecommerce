import { Injectable, inject } from '@angular/core';
import {
  HttpRequest,
  HttpHandler,
  HttpEvent,
  HttpInterceptor,
  HttpErrorResponse,
  HttpInterceptorFn,
} from '@angular/common/http';
import { Observable, throwError } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { AuthService } from '../services/auth.service';
import { Router } from '@angular/router';

// Functional interceptor for Angular 15+ standalone apps
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const authService = inject(AuthService);
  const router = inject(Router);

  // Get the current JWT token
  const token = authService.getToken();
  
  // Debug logging
  console.log('AuthInterceptor - Request URL:', req.url);
  console.log('AuthInterceptor - Token retrieved:', token ? 'YES' : 'NO');
  console.log('AuthInterceptor - Token value:', token);

  // Clone the request and add the Authorization header if token exists
  let authRequest = req;
  if (token) {
    authRequest = req.clone({
      setHeaders: {
        Authorization: `Bearer ${token}`,
      },
    });
    console.log('AuthInterceptor - Authorization header added');
  } else {
    console.log('AuthInterceptor - No token found, request will be sent without authorization');
  }

  // Handle the request and catch 401 errors
  return next(authRequest).pipe(
    catchError((error: HttpErrorResponse) => {
      if (error.status === 401) {
        // Token is invalid or expired
        console.log('Authentication failed, redirecting to login...');
        authService.logout();
        router.navigate(['/auth/login']);
      }
      return throwError(() => error);
    })
  );
};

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
