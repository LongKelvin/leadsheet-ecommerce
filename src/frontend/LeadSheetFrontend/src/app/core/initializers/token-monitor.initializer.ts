import { inject } from '@angular/core';
import { TokenMonitorService } from '../services/token-monitor.service';
import { AuthService } from '../services/auth.service';

/**
 * Application initializer that starts token monitoring
 * This runs when the app starts up
 */
export function initializeTokenMonitoring(): () => void {
  return () => {
    const tokenMonitor = inject(TokenMonitorService);
    const authService = inject(AuthService);
    
    console.log('🚀 App Initializer: Starting token monitoring system...');
    
    // Initialize auth service from storage first
    authService.initializeFromStorage();
    
    // Start monitoring
    tokenMonitor.startMonitoring();
    
    console.log('✅ App Initializer: Token monitoring system started');
  };
}