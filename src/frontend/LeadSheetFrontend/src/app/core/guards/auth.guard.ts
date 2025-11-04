import { Injectable, inject } from '@angular/core';
import { Router, ActivatedRouteSnapshot, RouterStateSnapshot } from '@angular/router';
import { Observable, of } from 'rxjs';
import { map, catchError, tap } from 'rxjs/operators';
import { AuthService } from '../services/auth.service';

export function authGuard(route: ActivatedRouteSnapshot, state: RouterStateSnapshot): Observable<boolean> {
  const authService = inject(AuthService);
  const router = inject(Router);

  console.log('AuthGuard: Checking authentication for route:', state.url);

  // If user is not authenticated, redirect to login
  if (!authService.isAuthenticated()) {
    console.log('AuthGuard: User not authenticated, redirecting to login');
    router.navigate(['/auth/login'], { 
      queryParams: { returnUrl: state.url } 
    });
    return of(false);
  }

  // Check if token is valid and not expired
  if (!authService.hasValidToken()) {
    console.log('AuthGuard: Token expired or invalid, attempting refresh...');
    
    // Try to refresh token
    return authService.refreshToken().pipe(
      map(() => {
        console.log('AuthGuard: Token refresh successful');
        return true;
      }),
      catchError((error) => {
        console.log('AuthGuard: Token refresh failed, redirecting to login');
        router.navigate(['/auth/login'], { 
          queryParams: { returnUrl: state.url } 
        });
        return of(false);
      })
    );
  }

  // Check if token will expire soon and attempt refresh
  const timeUntilExpiry = authService.getTimeUntilExpiry();
  const fiveMinutes = 5 * 60 * 1000; // 5 minutes in milliseconds

  if (timeUntilExpiry <= fiveMinutes) {
    console.log('AuthGuard: Token expires soon, attempting proactive refresh...');
    
    // Proactively refresh token but don't block navigation
    authService.refreshToken().subscribe({
      next: () => console.log('AuthGuard: Proactive token refresh successful'),
      error: (err) => console.log('AuthGuard: Proactive token refresh failed, will be handled later')
    });
  }

  console.log('AuthGuard: Authentication valid, allowing access');
  return of(true);
}

// Class-based guard for compatibility
@Injectable({
  providedIn: 'root',
})
export class AuthGuard {
  constructor(
    private authService: AuthService,
    private router: Router
  ) {}

  canActivate(
    route: ActivatedRouteSnapshot,
    state: RouterStateSnapshot
  ): Observable<boolean> {
    return authGuard(route, state);
  }

  canActivateChild(
    route: ActivatedRouteSnapshot,
    state: RouterStateSnapshot
  ): Observable<boolean> {
    return this.canActivate(route, state);
  }
}