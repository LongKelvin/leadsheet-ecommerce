import { Injectable, inject, signal, computed } from '@angular/core';
import { Router } from '@angular/router';
import { BehaviorSubject, Observable, throwError, of } from 'rxjs';
import { map, catchError, tap, finalize, switchMap } from 'rxjs/operators';
import {
  AuthApiClient,
  RegisterUserCommand,
  LoginUserCommand,
  ConfirmEmailCommand,
  ChangePasswordCommand,
  RequestPasswordResetCommand,
  ResetPasswordCommand,
  UserDto,
  UserType,
  UserStatus,
  ApiException,
} from '../../api/auth-client';
import {
  AuthError,
  AuthState,
  AuthUser,
  ChangePasswordRequest,
  LoginRequest,
  RegisterRequest,
  ResetPasswordRequest,
} from '../models/auth.models';
import { HttpClient, HttpHeaders } from '@angular/common/http';

@Injectable({
  providedIn: 'root',
})
export class AuthService {

  private readonly authClient: AuthApiClient;
  private readonly router: Router;
  private readonly http: HttpClient;

  // Token management
  private readonly TOKEN_KEY = 'auth_token';
  private readonly USER_KEY = 'auth_user';
  private readonly REFRESH_TOKEN_KEY = 'refresh_token';

  // State management using signals
  private readonly _authState = signal<AuthState>({
    user: null,
    isAuthenticated: false,
    isLoading: false,
    token: null,
  });

  // Legacy BehaviorSubject for backward compatibility
  private readonly _currentUser$ = new BehaviorSubject<AuthUser | null>(null);
  private readonly _isAuthenticated$ = new BehaviorSubject<boolean>(false);
  private readonly _isLoading$ = new BehaviorSubject<boolean>(false);

  // Public observables
  readonly currentUser$ = this._currentUser$.asObservable();
  readonly isAuthenticated$ = this._isAuthenticated$.asObservable();
  readonly isLoading$ = this._isLoading$.asObservable();

  // Computed signals
  readonly authState = this._authState.asReadonly();
  readonly currentUser = computed(() => this._authState().user);
  readonly isAuthenticated = computed(() => this._authState().isAuthenticated);
  readonly isLoading = computed(() => this._authState().isLoading);
  readonly userRoles = computed(() => this._authState().user?.roles || []);
  readonly userType = computed(() => this._authState().user?.userType);
  readonly isAdmin = computed(
    () =>
      this.userRoles().includes('Admin') ||
      this._authState().user?.userType === UserType.Admin
  );
  readonly isModerator = computed(
    () =>
      this.userRoles().includes('Moderator') ||
      this._authState().user?.userType === UserType.Moderator
  );

  apiUrl: any = 'https://localhost:5001'

  constructor() {

    // Use inject() in constructor, not as class properties
    this.authClient = inject(AuthApiClient);
    this.router = inject(Router);
    this.http = inject(HttpClient);

    this.initializeAuthState();
  }

  /**
   * Initialize authentication state from stored data
   */
  private initializeAuthState(): void {
    try {
      const token = this.getStoredToken();
      const userData = this.getStoredUser();

      if (token && userData) {
        this.updateAuthState({
          user: userData,
          isAuthenticated: true,
          isLoading: false,
          token,
        });
      }
    } catch (error) {
      console.error('Error initializing auth state:', error);
      this.clearStoredData();
    }
  }

  /**
   * Register a new user
   */
  register(
    request: RegisterRequest
  ): Observable<{ user: AuthUser; message: string }> {
    this.setLoading(true);

    const command = new RegisterUserCommand({
      email: request.email,
      userName: request.userName,
      password: request.password,
      confirmPassword: request.confirmPassword,
      firstName: request.firstName,
      lastName: request.lastName,
      userType: request.userType,
    });

    return this.authClient.register(command).pipe(
      map((result) => {
        if (result.succeeded && result.data) {
          const user = this.mapUserDtoToAuthUser(result.data);
          return { user, message: result.message || 'Registration successful' };
        } else {
          throw this.createAuthError(
            result.message || 'Registration failed',
            result.errors || []
          );
        }
      }),
      catchError((error) => this.handleError(error)),
      finalize(() => this.setLoading(false))
    );
  }

  /**
   * Login user - Two-step authentication flow
   */
  login(
    request: LoginRequest
  ): Observable<{ user: AuthUser; message: string }> {
    this.setLoading(true);

    const command = new LoginUserCommand({
      emailOrUserName: request.emailOrUserName,
      password: request.password,
    });

    return this.authClient.login(command).pipe(
      switchMap((result) => {
        if (result.succeeded) {
          // Step 2: If validation succeeds, call OpenIddict token endpoint
          return this.getTokenFromOpenIddict(
            request.emailOrUserName,
            request.password
          ).pipe(
            map((tokenResponse) => {
              // Handle successful token acquisition
              this.handleSuccessfulTokenLogin(result.data,
                tokenResponse,
                result.message || 'Login successful'
              );
              return {
                user: this.currentUser()!,
                message: result.message || 'Login successful',
              };
            })
          );
        } else {
          throw this.createAuthError(
            result.message || 'Login failed',
            result.errors || []
          );
        }
      }),
      catchError((error) => this.handleError(error)),
      finalize(() => this.setLoading(false))
    );
  }

  loginWithGoogle(returnUrl: string = '/home'): void {
    const googleLoginUrl = `${this.apiUrl}/connect/google?returnUrl=${encodeURIComponent(returnUrl)}`;
    window.location.href = googleLoginUrl;
  }

  handleGoogleCallback(): Observable<any> {
    return this.http.get(`${this.apiUrl}/connect/google/callback`, { withCredentials: true }).pipe(
      tap((response: any) => {
        if (response.access_token && response.refresh_token) {

          this.storeToken(response.access_token);
          this.storeRefreshToken(response.refresh_token);
        }
      }),
      catchError(error => {
        console.error('Google callback error:', error);
        return throwError(() => new Error('Google authentication failed'));
      })
    );
  }

  /**
   * Call OpenIddict /connect/token endpoint to get JWT tokens
   */
  private getTokenFromOpenIddict(
    username: string,
    password: string
  ): Observable<any> {
    const tokenUrl = 'https://localhost:5001/connect/token'; // Adjust this URL to your OpenIddict endpoint, JUST FOR TEST ONLY

    const body = new URLSearchParams({
      grant_type: 'password',
      username: username,
      password: password,
      client_id: 'lead-sheet-client',
      client_secret: '901564A5-E7FE-42CB-B10D-61EF6A8F3654',
      scope: 'userservice_api',
    });

    const headers = {
      'Content-Type': 'application/x-www-form-urlencoded',
    };

    // Using HttpClient to make the token request
    return this.http.post(tokenUrl, body.toString(), { headers }).pipe(
      catchError((error) => {
        console.error('Token request failed:', error);
        throw this.createAuthError('Failed to obtain access token', [
          'Token request failed',
        ]);
      })
    );
  }

    /**
   * Handle successful token login
   */
  private handleSuccessfulTokenLogin(
    userData: UserDto | undefined,
    tokenResponse: any,
    message: string
  ): void {
    if (!userData) {
      throw this.createAuthError('User data is missing after login.', []);
    }

    // Extract tokens from OpenIddict response
    const accessToken = tokenResponse.access_token;
    const refreshToken = tokenResponse.refresh_token;

    let authUser = this.mapUserDtoToAuthUser(userData);

    // Store the real tokens
    this.storeToken(accessToken);
    if (refreshToken) {
      this.storeRefreshToken(refreshToken);
    }
    this.storeUser(authUser);

    this.updateAuthState({
      user: authUser,
      isAuthenticated: true,
      token: accessToken,
    });
  }

  /**
   * Store refresh token
   */
  private storeRefreshToken(refreshToken: string): void {
    if (typeof localStorage !== 'undefined') {
      localStorage.setItem(this.REFRESH_TOKEN_KEY, refreshToken);
    }
  }

  /**
   * Logout user
   */
  logout(): Observable<void> {
    this.setLoading(true);

    return this.authClient.logout().pipe(
      tap(() => {
        this.handleLogout();
      }),
      map(() => void 0),
      catchError((error) => {
        // Even if logout fails on server, clear local state
        this.handleLogout();
        return of(void 0);
      }),
      finalize(() => this.setLoading(false))
    );
  }

  /**
   * Confirm email
   */
  confirmEmail(userId: string, token: string): Observable<string> {
    this.setLoading(true);

    const command = new ConfirmEmailCommand({ userId, token });

    return this.authClient.confirmEmail(command).pipe(
      map((result) => {
        if (result.succeeded) {
          return result.message || 'Email confirmed successfully';
        } else {
          throw this.createAuthError(
            result.message || 'Email confirmation failed',
            result.errors || []
          );
        }
      }),
      catchError((error) => this.handleError(error)),
      finalize(() => this.setLoading(false))
    );
  }

  /**
   * Change password
   */
  changePassword(request: ChangePasswordRequest): Observable<string> {
    this.setLoading(true);

    const command = new ChangePasswordCommand({
      userId: request.userId,
      currentPassword: request.currentPassword,
      newPassword: request.newPassword,
      confirmNewPassword: request.confirmNewPassword,
    });

    let token = this.getStoredToken();

    return this.authClient.changePassword(command,token).pipe(
      map((result) => {
        if (result.succeeded) {
          return result.message || 'Password changed successfully';
        } else {
          throw this.createAuthError(
            result.message || 'Password change failed',
            result.errors || []
          );
        }
      }),
      catchError((error) => this.handleError(error)),
      finalize(() => this.setLoading(false))
    );
  }

  /**
   * Request password reset
   */
  requestPasswordReset(email: string): Observable<string> {
    this.setLoading(true);

    const command = new RequestPasswordResetCommand({ email });

    return this.authClient.requestReset(command).pipe(
      map((result) => {
        if (result.succeeded) {
          return result.message || 'Password reset email sent';
        } else {
          throw this.createAuthError(
            result.message || 'Password reset request failed',
            result.errors || []
          );
        }
      }),
      catchError((error) => this.handleError(error)),
      finalize(() => this.setLoading(false))
    );
  }

  /**
   * Reset password
   */
  resetPassword(request: ResetPasswordRequest): Observable<string> {
    this.setLoading(true);

    const command = new ResetPasswordCommand({
      email: request.email,
      token: request.token,
      newPassword: request.newPassword,
      confirmNewPassword: request.confirmNewPassword,
    });

    return this.authClient.resetPassword(command).pipe(
      map((result) => {
        if (result.succeeded) {
          return result.message || 'Password reset successfully';
        } else {
          throw this.createAuthError(
            result.message || 'Password reset failed',
            result.errors || []
          );
        }
      }),
      catchError((error) => this.handleError(error)),
      finalize(() => this.setLoading(false))
    );
  }

  /**
   * Check if user has specific role
   */
  hasRole(role: string): boolean {
    return this.userRoles().includes(role);
  }

  /**
   * Check if user has any of the specified roles
   */
  hasAnyRole(roles: string[]): boolean {
    return roles.some((role) => this.hasRole(role));
  }

  /**
   * Check if user has all specified roles
   */
  hasAllRoles(roles: string[]): boolean {
    return roles.every((role) => this.hasRole(role));
  }

  /**
   * Check if user has specific user type
   */
  hasUserType(userType: UserType): boolean {
    return this.userType() === userType;
  }

  /**
   * Get current user ID
   */
  getCurrentUserId(): string | null {
    return this.currentUser()?.id || null;
  }

  /**
   * Get current user email
   */
  getCurrentUserEmail(): string | null {
    return this.currentUser()?.email || null;
  }

  /**
   * Refresh authentication state
   */
  refreshAuth(): Observable<AuthUser | null> {
    // This would typically call a refresh endpoint
    // For now, we'll just return the current user
    return of(this.currentUser());
  }

  /**
   * Clear authentication state
   */
  clearAuth(): void {
    this.handleLogout();
  }

  // Private helper methods

  public updateAuthState(newState: Partial<AuthState>): void {
    const currentState = this._authState();
    const updatedState = { ...currentState, ...newState };

    this._authState.set(updatedState);

    // Update legacy BehaviorSubjects
    this._currentUser$.next(updatedState.user);
    this._isAuthenticated$.next(updatedState.isAuthenticated);
    this._isLoading$.next(updatedState.isLoading);
  }

  private setLoading(loading: boolean): void {
    this.updateAuthState({ isLoading: loading });
  }

  private handleSuccessfulLogin(user: AuthUser | null, message: string): void {
    // In a real implementation, you'd receive user data and token from the login response
    // For demo purposes, we'll create a mock user
    const mockUser: AuthUser = {
      id: '123',
      userName: 'testuser',
      email: 'test@example.com',
      firstName: 'Test',
      lastName: 'User',
      fullName: 'Test User',
      userType: UserType.Member,
      status: UserStatus.Active,
      roles: ['User'],
      createdAt: new Date(),
      lastLoginAt: new Date(),
    };

    const authUser = user || mockUser;
    const token = 'mock-jwt-token'; // This would come from the server

    this.storeToken(token);
    this.storeUser(authUser);

    this.updateAuthState({
      user: authUser,
      isAuthenticated: true,
      token,
    });
  }

  private handleLogout(): void {
    this.clearStoredData();
    this.updateAuthState({
      user: null,
      isAuthenticated: false,
      token: null,
    });
    this.router.navigate(['/auth/login']);
  }

  private mapUserDtoToAuthUser(userDto: UserDto): AuthUser {
    return {
      id: userDto.id || '',
      userName: userDto.userName || '',
      email: userDto.email || '',
      firstName: userDto.firstName || '',
      lastName: userDto.lastName || '',
      fullName: userDto.fullName || '',
      userType: userDto.userType || UserType.Anonymous,
      status: userDto.status || UserStatus.Active,
      roles: userDto.roles || [],
      createdAt: userDto.createdAt || new Date(),
      lastLoginAt: userDto.lastLoginAt,
    };
  }

  private createAuthError(
    message: string,
    errors: string[],
    status?: number
  ): AuthError {
    return { message, errors, status };
  }

  private handleError(error: any): Observable<never> {
    let authError: AuthError;

    if (ApiException.isApiException(error)) {
      authError = {
        message: error.message || 'An error occurred',
        errors: error.result?.errors || [],
        status: error.status,
      };
    } else if (error.error) {
      authError = {
        message: error.error.message || error.message || 'An error occurred',
        errors: error.error.errors || [],
        status: error.status,
      };
    } else {
      authError = {
        message: error.message || 'An unexpected error occurred',
        errors: [],
        status: error.status,
      };
    }

    console.error('Auth Service Error:', authError);
    return throwError(() => authError);
  }

  // Token and user storage methods

  private storeToken(token: string): void {
    if (typeof localStorage !== 'undefined') {
      localStorage.setItem(this.TOKEN_KEY, token);
    }
  }

  private getStoredToken(): string | null {
    if (typeof localStorage !== 'undefined') {
      return localStorage.getItem(this.TOKEN_KEY);
    }
    return null;
  }

  public storeUser(user: AuthUser): void {
    if (typeof localStorage !== 'undefined') {
      localStorage.setItem(this.USER_KEY, JSON.stringify(user));
    }
  }

  private getStoredUser(): AuthUser | null {
    if (typeof localStorage !== 'undefined') {
      const userData = localStorage.getItem(this.USER_KEY);
      if (userData) {
        try {
          const parsed = JSON.parse(userData);
          // Convert date strings back to Date objects
          return {
            ...parsed,
            createdAt: new Date(parsed.createdAt),
            lastLoginAt: parsed.lastLoginAt
              ? new Date(parsed.lastLoginAt)
              : undefined,
          };
        } catch (error) {
          console.error('Error parsing stored user data:', error);
          return null;
        }
      }
    }
    return null;
  }

  private getAuthHeaders(): HttpHeaders {
    const token = this.getStoredToken();
    return new HttpHeaders({
      'Authorization': `Bearer ${token}`,
      'Content-Type': 'application/json'
    });
  }


  private clearStoredData(): void {
    if (typeof localStorage !== 'undefined') {
      localStorage.removeItem(this.TOKEN_KEY);
      localStorage.removeItem(this.USER_KEY);
      localStorage.removeItem(this.REFRESH_TOKEN_KEY);
    }
  }

  /**
   * Get current authentication token
   */
  getToken(): string | null {
    return this._authState().token || this.getStoredToken();
  }

  /**
   * Check if token exists (for guards)
   */
  hasValidToken(): boolean {
    const token = this.getToken();
    return !!token; // In a real app, you'd also check token expiration
  }
}
