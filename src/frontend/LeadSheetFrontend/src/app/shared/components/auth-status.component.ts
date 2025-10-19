import { Component, inject, OnDestroy, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { AuthService } from '../../core/services/auth.service';
import { TokenMonitorService } from '../../core/services/token-monitor.service';
import { Subscription, interval } from 'rxjs';

@Component({
  selector: 'app-auth-status',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="auth-status-widget" [class.authenticated]="isAuthenticated" [class.warning]="willExpireSoon">
      <div class="status-header">
        <h4>🔐 Authentication Status</h4>
        <button (click)="toggleDetails()" class="toggle-btn">
          {{ showDetails ? '▼' : '▶' }} Details
        </button>
      </div>
      
      <div class="status-summary">
        <div class="status-item">
          <span class="label">Status:</span>
          <span class="value" [class.success]="isAuthenticated" [class.error]="!isAuthenticated">
            {{ isAuthenticated ? '✅ Authenticated' : '❌ Not Authenticated' }}
          </span>
        </div>
        
        <div class="status-item" *ngIf="isAuthenticated">
          <span class="label">Token:</span>
          <span class="value" [class.warning]="willExpireSoon">
            {{ willExpireSoon ? '⏰ Expires Soon' : '✅ Valid' }}
          </span>
        </div>
        
        <div class="status-item" *ngIf="isAuthenticated">
          <span class="label">Time Until Expiry:</span>
          <span class="value">{{ formatTime(timeUntilExpiry) }}</span>
        </div>
      </div>
      
      <div class="status-details" *ngIf="showDetails">
        <div class="detail-section">
          <h5>User Information</h5>
          <div class="detail-item" *ngIf="currentUser">
            <span class="label">Email:</span>
            <span class="value">{{ currentUser.email }}</span>
          </div>
          <div class="detail-item" *ngIf="currentUser">
            <span class="label">Name:</span>
            <span class="value">{{ currentUser.firstName }} {{ currentUser.lastName }}</span>
          </div>
          <div class="detail-item" *ngIf="!currentUser">
            <span class="value error">No user data available</span>
          </div>
        </div>
        
        <div class="detail-section">
          <h5>Token Information</h5>
          <div class="detail-item">
            <span class="label">Has Valid Token:</span>
            <span class="value" [class.success]="hasValidToken" [class.error]="!hasValidToken">
              {{ hasValidToken ? 'Yes' : 'No' }}
            </span>
          </div>
          <div class="detail-item">
            <span class="label">Token in Storage:</span>
            <span class="value">{{ hasTokenInStorage ? 'Yes' : 'No' }}</span>
          </div>
          <div class="detail-item">
            <span class="label">Last Check:</span>
            <span class="value">{{ lastChecked | date:'medium' }}</span>
          </div>
        </div>
        
        <div class="detail-section">
          <h5>Actions</h5>
          <div class="action-buttons">
            <button (click)="forceTokenCheck()" class="action-btn">🔍 Check Token</button>
            <button (click)="refreshToken()" class="action-btn" [disabled]="!isAuthenticated">🔄 Refresh Token</button>
            <button (click)="clearStorage()" class="action-btn warning">🗑️ Clear Storage</button>
            <button (click)="logout()" class="action-btn danger" [disabled]="!isAuthenticated">🚪 Logout</button>
          </div>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .auth-status-widget {
      position: fixed;
      top: 20px;
      right: 20px;
      background: white;
      border: 2px solid #e2e8f0;
      border-radius: 8px;
      padding: 16px;
      max-width: 400px;
      box-shadow: 0 4px 6px rgba(0, 0, 0, 0.1);
      z-index: 1000;
      font-family: monospace;
      font-size: 12px;
    }
    
    .auth-status-widget.authenticated {
      border-color: #10b981;
    }
    
    .auth-status-widget.warning {
      border-color: #f59e0b;
      background: #fffbeb;
    }
    
    .status-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: 12px;
    }
    
    .status-header h4 {
      margin: 0;
      font-size: 14px;
    }
    
    .toggle-btn {
      background: none;
      border: 1px solid #d1d5db;
      border-radius: 4px;
      padding: 4px 8px;
      cursor: pointer;
      font-size: 10px;
    }
    
    .status-item, .detail-item {
      display: flex;
      justify-content: space-between;
      margin-bottom: 8px;
    }
    
    .label {
      font-weight: bold;
      color: #6b7280;
    }
    
    .value {
      color: #1f2937;
    }
    
    .value.success {
      color: #10b981;
    }
    
    .value.error {
      color: #ef4444;
    }
    
    .value.warning {
      color: #f59e0b;
    }
    
    .detail-section {
      margin-top: 16px;
      padding-top: 12px;
      border-top: 1px solid #e5e7eb;
    }
    
    .detail-section h5 {
      margin: 0 0 8px 0;
      font-size: 12px;
      color: #374151;
    }
    
    .action-buttons {
      display: flex;
      flex-wrap: wrap;
      gap: 8px;
      margin-top: 8px;
    }
    
    .action-btn {
      padding: 4px 8px;
      border: 1px solid #d1d5db;
      border-radius: 4px;
      background: white;
      cursor: pointer;
      font-size: 10px;
    }
    
    .action-btn:hover {
      background: #f9fafb;
    }
    
    .action-btn:disabled {
      opacity: 0.5;
      cursor: not-allowed;
    }
    
    .action-btn.warning {
      border-color: #f59e0b;
      color: #f59e0b;
    }
    
    .action-btn.danger {
      border-color: #ef4444;
      color: #ef4444;
    }
  `]
})
export class AuthStatusComponent implements OnInit, OnDestroy {
  private readonly authService = inject(AuthService);
  private readonly tokenMonitor = inject(TokenMonitorService);
  
  showDetails = false;
  
  // Current state
  isAuthenticated = false;
  hasValidToken = false;
  hasTokenInStorage = false;
  timeUntilExpiry = 0;
  willExpireSoon = false;
  lastChecked = new Date();
  currentUser: any = null;
  
  private subscription?: Subscription;

  ngOnInit(): void {
    // Update state every second
    this.subscription = interval(1000).subscribe(() => {
      this.updateState();
    });
    
    // Initial state
    this.updateState();
  }

  ngOnDestroy(): void {
    this.subscription?.unsubscribe();
  }

  private updateState(): void {
    this.isAuthenticated = this.authService.isAuthenticated();
    this.hasValidToken = this.authService.hasValidToken();
    this.hasTokenInStorage = !!localStorage.getItem('auth_token');
    this.timeUntilExpiry = this.authService.getTimeUntilExpiry();
    this.willExpireSoon = this.timeUntilExpiry <= 5 * 60 * 1000 && this.timeUntilExpiry > 0; // 5 minutes
    this.currentUser = this.authService.currentUser();
    
    const status = this.tokenMonitor.getCurrentStatus();
    this.lastChecked = status.lastChecked;
  }

  toggleDetails(): void {
    this.showDetails = !this.showDetails;
  }

  forceTokenCheck(): void {
    this.tokenMonitor.forceCheck();
    console.log('🔍 Manual token check triggered');
  }

  refreshToken(): void {
    this.authService.refreshToken().subscribe({
      next: () => console.log('✅ Manual token refresh successful'),
      error: (err) => console.log('❌ Manual token refresh failed', err)
    });
  }

  clearStorage(): void {
    localStorage.removeItem('auth_token');
    localStorage.removeItem('refresh_token');
    localStorage.removeItem('auth_user');
    localStorage.removeItem('token_expiry');
    console.log('🗑️ Cleared all authentication storage');
    this.updateState();
  }

  logout(): void {
    this.authService.logout();
    console.log('🚪 Manual logout triggered');
  }

  formatTime(milliseconds: number): string {
    if (milliseconds <= 0) return 'Expired';
    
    const minutes = Math.floor(milliseconds / 60000);
    const seconds = Math.floor((milliseconds % 60000) / 1000);
    
    if (minutes > 60) {
      const hours = Math.floor(minutes / 60);
      const remainingMinutes = minutes % 60;
      return `${hours}h ${remainingMinutes}m`;
    }
    
    return `${minutes}m ${seconds}s`;
  }
}