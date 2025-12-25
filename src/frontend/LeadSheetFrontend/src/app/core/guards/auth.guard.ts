import { Injectable, inject } from '@angular/core';
import { Router, ActivatedRouteSnapshot, RouterStateSnapshot } from '@angular/router';
import { Observable, of } from 'rxjs';
import { map, catchError, tap } from 'rxjs/operators';
import { AuthService } from '../services/auth.service';
import { AuthFlowService } from '../services/auth-flow.service';

export function authGuard(route: ActivatedRouteSnapshot, state: RouterStateSnapshot): Observable<boolean> {
  const authService = inject(AuthService);
  const authFlowService = inject(AuthFlowService);
  const router = inject(Router);

  // If user is not authenticated, redirect to login with reason
  if (!authService.isAuthenticated()) {
    // Use AuthFlowService for proper redirect with reason
    authFlowService.redirectToLogin(state.url, 'auth_required');
    return of(false);
  }

  // Check if token is valid and not expired
  if (!authService.hasValidToken()) {
    // Try to refresh token
    return authService.refreshToken().pipe(
      map(() => {
        return true;
      }),
      catchError((error) => {
        // Use AuthFlowService with session_expired reason
        authFlowService.redirectToLogin(state.url, 'session_expired');
        return of(false);
      })
    );
  }

  // Check if token will expire soon and attempt refresh
  const timeUntilExpiry = authService.getTimeUntilExpiry();
  const fiveMinutes = 5 * 60 * 1000; // 5 minutes in milliseconds

  if (timeUntilExpiry <= fiveMinutes) {
    // Proactively refresh token but don't block navigation
    authService.refreshToken().subscribe({
      next: () => {},
      error: (err) => {}
    });
  }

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