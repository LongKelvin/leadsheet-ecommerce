import { Injectable, inject, PLATFORM_ID } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { AuthService } from './auth.service';
import { Router } from '@angular/router';
import { BehaviorSubject, interval, Subscription } from 'rxjs';
import { filter } from 'rxjs/operators';

export interface TokenStatus {
  isValid: boolean;
  timeUntilExpiry: number;
  willExpireSoon: boolean;
  lastChecked: Date;
}

@Injectable({
  providedIn: 'root'
})
export class TokenMonitorService {
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  private readonly platformId = inject(PLATFORM_ID);

  private monitorSubscription?: Subscription;
  private readonly _tokenStatus = new BehaviorSubject<TokenStatus>({
    isValid: false,
    timeUntilExpiry: 0,
    willExpireSoon: false,
    lastChecked: new Date()
  });

  // Public observable for token status
  readonly tokenStatus$ = this._tokenStatus.asObservable();

  // Monitor every 30 seconds
  private readonly MONITOR_INTERVAL = 30 * 1000;
  private readonly WARNING_THRESHOLD = 5 * 60 * 1000; // 5 minutes

  constructor() {
    this.startMonitoring();
  }

  /**
   * Start monitoring token status
   */
  startMonitoring(): void {
    if (!isPlatformBrowser(this.platformId)) {
      return;
    }

    this.stopMonitoring();

    console.log('🔍 TokenMonitor: Starting token health monitoring...');

    // Check immediately
    this.checkTokenStatus();

    // Then check every interval, but only when authenticated
    this.monitorSubscription = interval(this.MONITOR_INTERVAL)
      .pipe(
        filter(() => this.authService.isAuthenticated())
      )
      .subscribe(() => {
        this.checkTokenStatus();
      });
  }

  /**
   * Stop monitoring
   */
  stopMonitoring(): void {
    if (this.monitorSubscription) {
      this.monitorSubscription.unsubscribe();
      this.monitorSubscription = undefined;
      console.log('⏹️ TokenMonitor: Stopped monitoring');
    }
  }

  /**
   * Check current token status
   */
  private checkTokenStatus(): void {
    const isAuthenticated = this.authService.isAuthenticated();
    const hasValidToken = this.authService.hasValidToken();
    const timeUntilExpiry = this.authService.getTimeUntilExpiry();
    const willExpireSoon = timeUntilExpiry <= this.WARNING_THRESHOLD;

    const status: TokenStatus = {
      isValid: isAuthenticated && hasValidToken,
      timeUntilExpiry,
      willExpireSoon: willExpireSoon && hasValidToken,
      lastChecked: new Date()
    };

    this._tokenStatus.next(status);

    // Log status changes
    this.logStatusIfChanged(status);

    // Handle token issues
    if (isAuthenticated && !hasValidToken) {
      console.log('⚠️ TokenMonitor: Invalid token detected, attempting refresh...');
      this.handleInvalidToken();
    } else if (willExpireSoon && hasValidToken) {
      console.log('⏰ TokenMonitor: Token expires soon, attempting proactive refresh...');
      this.handleTokenExpiringSoon();
    }
  }

  /**
   * Handle invalid token
   */
  private handleInvalidToken(): void {
    this.authService.refreshToken().subscribe({
      next: () => {
        console.log('✅ TokenMonitor: Token refresh successful');
        this.checkTokenStatus(); // Re-check after refresh
      },
      error: (err) => {
        console.log('❌ TokenMonitor: Token refresh failed, logging out');
        this.authService.logout();
      }
    });
  }

  /**
   * Handle token expiring soon
   */
  private handleTokenExpiringSoon(): void {
    this.authService.refreshToken().subscribe({
      next: () => {
        console.log('✅ TokenMonitor: Proactive token refresh successful');
        this.checkTokenStatus(); // Re-check after refresh
      },
      error: (err) => {
        console.log('⚠️ TokenMonitor: Proactive token refresh failed');
        // Don't logout immediately, let it fail naturally
      }
    });
  }

  /**
   * Log status changes for debugging
   */
  private logStatusIfChanged(newStatus: TokenStatus): void {
    const currentStatus = this._tokenStatus.value;
    
    if (currentStatus.isValid !== newStatus.isValid) {
      console.log(`🔄 TokenMonitor: Token validity changed: ${currentStatus.isValid} -> ${newStatus.isValid}`);
    }
    
    if (currentStatus.willExpireSoon !== newStatus.willExpireSoon) {
      console.log(`⏰ TokenMonitor: Token expiry warning changed: ${currentStatus.willExpireSoon} -> ${newStatus.willExpireSoon}`);
    }
    
    if (newStatus.isValid) {
      const minutesUntilExpiry = Math.round(newStatus.timeUntilExpiry / 60000);
      console.log(`🔍 TokenMonitor: Token expires in ${minutesUntilExpiry} minutes`);
    }
  }

  /**
   * Get current token status
   */
  getCurrentStatus(): TokenStatus {
    return this._tokenStatus.value;
  }

  /**
   * Force token status check
   */
  forceCheck(): void {
    this.checkTokenStatus();
  }

  /**
   * Cleanup on destroy
   */
  ngOnDestroy(): void {
    this.stopMonitoring();
  }
}