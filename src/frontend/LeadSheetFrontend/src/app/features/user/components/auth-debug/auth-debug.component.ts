import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { MatCardModule } from '@angular/material/card';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { AuthService } from '../../../../core/services/auth.service';
import { Router } from '@angular/router';

@Component({
  selector: 'app-auth-debug',
  standalone: true,
  imports: [CommonModule, MatCardModule, MatButtonModule, MatIconModule],
  template: `
    <div class="auth-debug-container">
      <mat-card>
        <mat-card-header>
          <mat-card-title>🔍 Authentication Debug Information</mat-card-title>
        </mat-card-header>
        
        <mat-card-content>
          <div class="debug-section">
            <h3>Authentication Status</h3>
            <p><strong>Is Authenticated:</strong> {{ isAuthenticated }}</p>
            <p><strong>Current User:</strong> {{ currentUser ? currentUser.email : 'None' }}</p>
            <p><strong>User ID:</strong> {{ currentUser ? currentUser.id : 'None' }}</p>
          </div>

          <div class="debug-section">
            <h3>Token Information</h3>
            <p><strong>Has Token:</strong> {{ hasToken ? 'YES' : 'NO' }}</p>
            <p><strong>Token Preview:</strong> {{ tokenPreview }}</p>
            <div *ngIf="hasToken">
              <p><strong>Token Format:</strong> {{ tokenFormat }}</p>
              <button mat-button (click)="decodeToken()">🔍 Decode Token</button>
              <div *ngIf="decodedToken" class="token-details">
                <h4>Decoded Token:</h4>
                <pre>{{ decodedToken }}</pre>
              </div>
            </div>
          </div>

          <div class="debug-section">
            <h3>Local Storage</h3>
            <p><strong>auth_token:</strong> {{ storedAuthToken ? 'EXISTS' : 'NOT FOUND' }}</p>
            <p><strong>auth_user:</strong> {{ storedUser ? 'EXISTS' : 'NOT FOUND' }}</p>
            <p><strong>refresh_token:</strong> {{ storedRefreshToken ? 'EXISTS' : 'NOT FOUND' }}</p>
          </div>

          <div class="debug-section" *ngIf="apiTestResult">
            <h3>API Test Result</h3>
            <pre>{{ apiTestResult }}</pre>
          </div>
        </mat-card-content>

        <mat-card-actions>
          <button 
            mat-raised-button 
            color="primary"
            (click)="goToLogin()">
            <mat-icon>login</mat-icon>
            Go to Login
          </button>
          <button 
            mat-button 
            (click)="testUserProfile()">
            <mat-icon>person</mat-icon>
            Test User Profile API
          </button>
          <button 
            mat-button 
            color="warn"
            (click)="clearStorage()">
            <mat-icon>clear</mat-icon>
            Clear All Storage
          </button>
        </mat-card-actions>
      </mat-card>
    </div>
  `,
  styles: [`
    .auth-debug-container {
      max-width: 800px;
      margin: 20px auto;
      padding: 20px;
      background: var(--theme-bg-secondary);
      border-radius: 8px;
      border: 1px solid var(--theme-border);
    }

    .debug-section {
      margin-bottom: 20px;
      padding: 15px;
      background: var(--theme-bg-primary);
      border-radius: 6px;
      border: 1px solid var(--theme-border);
    }

    .debug-section h3 {
      margin-top: 0;
      color: var(--theme-accent-primary);
    }

    .debug-section p {
      margin: 8px 0;
      font-family: monospace;
    }

    .debug-actions {
      display: flex;
      gap: 10px;
      flex-wrap: wrap;
    }

    .btn {
      padding: 8px 16px;
      border: none;
      border-radius: 4px;
      cursor: pointer;
      font-size: 14px;
    }

    .btn-primary {
      background: var(--theme-accent-primary);
      color: white;
    }

    .btn-secondary {
      background: var(--theme-accent-secondary);
      color: white;
    }

    .btn-danger {
      background: var(--theme-accent-danger, #dc3545);
      color: white;
    }

    .btn:hover {
      opacity: 0.9;
    }

    pre {
      background: var(--theme-bg-tertiary, #f8f9fa);
      padding: 10px;
      border-radius: 4px;
      overflow-x: auto;
      white-space: pre-wrap;
      font-size: 12px;
    }
  `]
})
export class AuthDebugComponent implements OnInit {
  isAuthenticated = false;
  currentUser: any = null;
  hasToken = false;
  tokenPreview = '';
  tokenFormat = '';
  decodedToken = '';
  storedAuthToken = '';
  storedUser = '';
  storedRefreshToken = '';
  apiTestResult = '';

  constructor(
    private authService: AuthService,
    private router: Router
  ) {}

  ngOnInit() {
    this.updateDebugInfo();
  }

  updateDebugInfo() {
    // Get authentication state
    this.isAuthenticated = this.authService.isAuthenticated();
    this.currentUser = this.authService.currentUser();
    
    // Get token information
    const token = this.authService.getToken();
    this.hasToken = !!token;
    this.tokenPreview = token ? token.substring(0, 50) + '...' : 'None';
    
    // Detect token format
    if (token) {
      if (token.startsWith('eyJ')) {
        this.tokenFormat = 'JWT (Base64 encoded)';
      } else if (token.length > 50) {
        this.tokenFormat = 'Long token (possibly encrypted)';
      } else {
        this.tokenFormat = 'Short token or API key';
      }
    } else {
      this.tokenFormat = 'No token';
    }

    // Get local storage information
    this.storedAuthToken = localStorage.getItem('auth_token') || '';
    this.storedUser = localStorage.getItem('auth_user') || '';
    this.storedRefreshToken = localStorage.getItem('refresh_token') || '';
  }

  goToLogin() {
    this.router.navigate(['/auth/login']);
  }

  testUserProfile() {
    const userId = this.currentUser?.id;
    if (!userId) {
      this.apiTestResult = 'ERROR: No user ID found. Please log in first.';
      return;
    }

    this.apiTestResult = 'Testing API call...';
    
    const token = this.authService.getToken();
    console.log('🔍 Debug - Token being sent:', token);
    console.log('🔍 Debug - Token format check:', token?.startsWith('eyJ') ? 'Looks like JWT' : 'Not standard JWT format');
    
    // Test both with Angular HTTP client (which should use interceptor) and fetch
    this.testWithFetch(userId, token);
    this.testWithAngularHttp(userId);
  }

  private testWithFetch(userId: string, token: string | null) {
    console.log('🧪 Testing with Fetch API...');
    fetch(`http://localhost:5041/api/users/${userId}`, {
      method: 'GET',
      headers: {
        'Authorization': `Bearer ${token}`,
        'Content-Type': 'application/json'
      }
    })
    .then(response => {
      console.log('Fetch response:', response.status, response.statusText);
      this.apiTestResult = `FETCH: ${response.status} ${response.statusText}`;
      return response.text();
    })
    .then(text => {
      this.apiTestResult += `\nResponse: ${text.substring(0, 200)}${text.length > 200 ? '...' : ''}`;
    })
    .catch(error => {
      this.apiTestResult = `FETCH ERROR: ${error.message}`;
    });
  }

  private testWithAngularHttp(userId: string) {
    // This should use the interceptor
    console.log('🧪 Testing with Angular HttpClient (should use interceptor)...');
    // Note: In a real implementation, we'd inject HttpClient and test here
    // For now, we'll just log that this would test the interceptor
    console.log('Angular HttpClient test would use the interceptor automatically');
  }

  clearStorage() {
    localStorage.clear();
    this.updateDebugInfo();
    this.apiTestResult = 'Local storage cleared. Please refresh the page.';
  }

  decodeToken() {
    const token = this.authService.getToken();
    if (!token) {
      this.decodedToken = 'No token to decode';
      return;
    }

    try {
      if (token.startsWith('eyJ')) {
        // This looks like a JWT token
        const parts = token.split('.');
        if (parts.length === 3) {
          const header = JSON.parse(atob(parts[0]));
          const payload = JSON.parse(atob(parts[1]));
          
          this.decodedToken = JSON.stringify({
            header: header,
            payload: payload,
            signature: parts[2].substring(0, 20) + '...'
          }, null, 2);
        } else {
          this.decodedToken = 'Invalid JWT format (should have 3 parts separated by dots)';
        }
      } else {
        this.decodedToken = 'Token does not appear to be a standard JWT format. Raw token:\n' + token;
      }
    } catch (error) {
      this.decodedToken = `Error decoding token: ${error}`;
    }
  }
}
