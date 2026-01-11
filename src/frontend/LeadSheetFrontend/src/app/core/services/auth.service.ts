import {
  Injectable,
  inject,
  signal,
  computed,
  PLATFORM_ID,
  Injector,
} from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { Router, ActivatedRoute } from '@angular/router';
import { BehaviorSubject, Observable, throwError, of, from } from 'rxjs';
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
  TokenResponse,
} from '../models/auth.models';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import { OAuthGrantType } from '../config/oauth-config';
import { createOAuthParams } from '../utils/create-oauth-params';
import {
  generateCodeChallenge,
  generateCodeVerifier,
} from '../utils/pkceOauthUtil';
import { AuthFlowService } from './auth-flow.service';

@Injectable({
  providedIn: 'root',
})
export class AuthService {
  private readonly authClient: AuthApiClient = inject(AuthApiClient);
  private readonly router: Router = inject(Router);
  private readonly route: ActivatedRoute = inject(ActivatedRoute);
  private readonly http: HttpClient = inject(HttpClient);
  private readonly platformId: Object = inject(PLATFORM_ID);
  private readonly injector: Injector = inject(Injector);

  // Token management
  private readonly TOKEN_KEY = 'auth_token';
  private readonly USER_KEY = 'auth_user';
  private readonly REFRESH_TOKEN_KEY = 'refresh_token';
  private readonly TOKEN_EXPIRY_KEY = 'token_expiry';

  // Token refresh timer
  private refreshTimer: any = null;
  private readonly REFRESH_THRESHOLD = 5 * 60 * 1000; // Refresh 5 minutes before expiry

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

  private readonly apiUrl: string = environment.apiUrl;

  constructor() {
    this.initializeAuthState();
  }

  /**
   * Public method to initialize authentication state from localStorage
   * Used by app initializers
   */
  initializeFromStorage(): void {
    this.initializeAuthState();
  }

  /**
   * Initialize authentication state from stored data
   */
  private initializeAuthState(): void {
    if (!isPlatformBrowser(this.platformId)) {
      return; // Skip in SSR
    }
    try {
      const token = this.getStoredToken();
      const userData = this.getStoredUser();

      if (token && userData) {
        // Check if token is expired
        if (this.isTokenExpired()) {
          this.attemptTokenRefresh();
        } else {
          this.updateAuthState({
            user: userData,
            isAuthenticated: true,
            isLoading: false,
            token,
          });
          this.scheduleTokenRefresh();
        }
      }
    } catch (error) {
      this.clearStoredData();
    }
  }

  /**
   * Check if current token is expired
   */
  private isTokenExpired(): boolean {
    if (!isPlatformBrowser(this.platformId)) {
      return false;
    }
    
    const expiryStr = localStorage.getItem(this.TOKEN_EXPIRY_KEY);
    if (!expiryStr) {
      return true; // No expiry stored, consider expired
    }
    
    const expiry = new Date(expiryStr);
    const now = new Date();
    return now >= expiry;
  }

  /**
   * Check if token will expire soon
   */
  private shouldRefreshToken(): boolean {
    if (!isPlatformBrowser(this.platformId)) {
      return false;
    }
    
    const expiryStr = localStorage.getItem(this.TOKEN_EXPIRY_KEY);
    if (!expiryStr) {
      return true;
    }
    
    const expiry = new Date(expiryStr);
    const now = new Date();
    const timeUntilExpiry = expiry.getTime() - now.getTime();
    return timeUntilExpiry <= this.REFRESH_THRESHOLD;
  }

  /**
   * Schedule automatic token refresh
   */
  private scheduleTokenRefresh(): void {
    this.clearRefreshTimer();
    
    if (!isPlatformBrowser(this.platformId)) {
      return;
    }
    
    const expiryStr = localStorage.getItem(this.TOKEN_EXPIRY_KEY);
    if (!expiryStr) {
      return;
    }
    
    const expiry = new Date(expiryStr);
    const now = new Date();
    const timeUntilRefresh = expiry.getTime() - now.getTime() - this.REFRESH_THRESHOLD;
    
    if (timeUntilRefresh > 0) {
      this.refreshTimer = setTimeout(() => {
        this.attemptTokenRefresh();
      }, timeUntilRefresh);
    } else {
      // Token should be refreshed immediately
      this.attemptTokenRefresh();
    }
  }

  /**
   * Clear refresh timer
   */
  private clearRefreshTimer(): void {
    if (this.refreshTimer) {
      clearTimeout(this.refreshTimer);
      this.refreshTimer = null;
    }
  }

  /**
   * Attempt token refresh silently
   */
  private attemptTokenRefresh(): void {
    if (!this.isAuthenticated()) {
      return;
    }
    
    this.refreshToken().subscribe({
      next: (response) => {
        this.scheduleTokenRefresh();
      },
      error: (err) => {
        this.handleLogout();
      }
    });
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
          return this.getTokenFromOpenIddict(
            request.emailOrUserName,
            request.password
          ).pipe(
            map((tokenResponse) => {
              this.handleSuccessfulTokenLogin(
                result.data,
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

  /**
   * Initiate Google Sign-In
   */
  loginWithGoogle(returnUrl: string = '/home'): void {
    if (!isPlatformBrowser(this.platformId)) {
      this.router.navigate(['/auth/login'], {
        queryParams: {
          error: 'Google login only available in browser environment',
        },
      });
      return;
    }

    this.setLoading(true);
    const state = Math.random().toString(36).substring(2);
    let codeVerifier: string;

    try {
      codeVerifier = generateCodeVerifier();
    } catch (error) {
      this.setLoading(false);
      this.router.navigate(['/auth/login'], {
        queryParams: { error: 'Failed to initiate Google Sign-In' },
      });
      return;
    }

    localStorage.setItem('oauth_state', state);
    localStorage.setItem('oauth_code_verifier', codeVerifier);
    // Note: returnUrl is already saved by AuthFlowService.redirectToLogin()
    // We don't save it again to avoid conflicts

    from(generateCodeChallenge(codeVerifier)).subscribe({
      next: (codeChallenge) => {
        // Use authority + authorizationEndpoint for APIM compatibility
        const authority = environment.oauth.authority || this.apiUrl;
        const authEndpoint = environment.oauth.authorizationEndpoint || '/connect/authorize';
        const authUrl = `${authority}${authEndpoint}?client_id=${encodeURIComponent(
          environment.oauth.clientId
        )}&provider=Google&scope=${encodeURIComponent(
          environment.oauth.scope
        )}&response_type=code&redirect_uri=${encodeURIComponent(
          environment.oauth.redirectUri
        )}&state=${state}&code_challenge=${encodeURIComponent(
          codeChallenge
        )}&code_challenge_method=S256`;
        window.location.href = authUrl;
      },
      error: (err) => {
        this.setLoading(false);
        this.router.navigate(['/auth/login'], {
          queryParams: { error: 'Failed to initiate Google Sign-In' },
        });
      },
    });
  }

  /**
   * Handle Google Sign-In callback
   */
  handleGoogleCallback(): Observable<{ user: AuthUser; message: string }> {
    // if (!isPlatformBrowser(this.platformId)) {
    //   console.warn('Google login skipped: running in SSR');
    //   return throwError(() => this.createAuthError('Google login only available in browser environment', []));
    // }

    this.setLoading(true);

    return this.route.queryParams.pipe(
      switchMap((params) => {
        const code = params['code'];
        const state = params['state'];
        const error = params['error'];
        const storedState = localStorage.getItem('oauth_state');

        if (error) {
          this.setLoading(false);
          return throwError(() =>
            this.createAuthError(`Google login failed: ${error}`, [])
          );
        }

        if (!code || !state) {
          this.setLoading(false);
          return throwError(() =>
            this.createAuthError('Invalid or missing OAuth parameters', [])
          );
        }

        // Validate state by checking against API (cached in Redis)
        return this.http
          .get(
            `${this.apiUrl}/api/auth/validate-state?state=${encodeURIComponent(
              state
            )}`
          )
          .pipe(
            switchMap((stateValid: any) => {
              if (!stateValid.isValid) {
                this.setLoading(false);
                return throwError(() =>
                  this.createAuthError(
                    'State mismatch - potential CSRF attack',
                    []
                  )
                );
              }

              localStorage.removeItem('oauth_state');
              // Use AuthFlowService to get the correct returnUrl and handle post-login flow
              // This preserves checkout context and pending cart
              const authFlowService = this.injector.get(AuthFlowService);

              return this.exchangeGoogleCodeForToken(code).pipe(
                switchMap((tokenResponse) =>
                  this.getCurrentUser().pipe(
                    map((result) => {
                      if (result.succeeded && result.data) {
                        this.handleSuccessfulTokenLogin(
                          result.data,
                          tokenResponse,
                          'Google login successful'
                        );
                        
                        // Use AuthFlowService to handle post-login navigation
                        // This ensures checkout context is preserved
                        const navigateToUrl = authFlowService.handlePostLogin();
                        this.router.navigateByUrl(navigateToUrl);
                        
                        return {
                          user: this.currentUser()!,
                          message: 'Google login successful',
                        };
                      }
                      throw this.createAuthError(
                        result.message || 'Failed to fetch user data',
                        result.errors || []
                      );
                    })
                  )
                )
              );
            }),
            catchError((err) => {
              this.setLoading(false);
              return throwError(() => this.handleError(err));
            })
          );
      }),
      catchError((err) => {
        this.setLoading(false);
        return throwError(() => this.handleError(err));
      }),
      finalize(() => this.setLoading(false))
    );
  }

  /**
   * Handle Google Sign-In callback with params
   */
  /**
   * Handle Google Sign-In callback with query params explicitly provided
   */
  handleGoogleCallbackWithParams(
    code: string,
    state: string,
    error?: string
  ): Observable<{ user: AuthUser; message: string }> {
    this.setLoading(true);

    if (error) {
      return throwError(() =>
        this.createAuthError(`Google login failed: ${error}`, [])
      ).pipe(finalize(() => this.setLoading(false)));
    }

    if (!code || !state) {
      return throwError(() =>
        this.createAuthError('Invalid or missing OAuth parameters', [])
      ).pipe(finalize(() => this.setLoading(false)));
    }

    // Validate state with your backend (e.g., Redis cache)
    return this.http
      .get<{ isValid: boolean }>(
        `${this.apiUrl}/api/auth/validate-state?state=${encodeURIComponent(
          state
        )}`
      )
      .pipe(
        switchMap((response) => {
          if (!response.isValid) {
            return throwError(() =>
              this.createAuthError('State mismatch - potential CSRF attack', [])
            );
          }

          localStorage.removeItem('oauth_state');
          // Use AuthFlowService to get the correct returnUrl and handle post-login flow
          // This preserves checkout context and pending cart
          const authFlowService = this.injector.get(AuthFlowService);

          return this.exchangeGoogleCodeForToken(code).pipe(
            switchMap((tokenResponse) =>
              this.getCurrentUser().pipe(
                map((result) => {
                  if (result.succeeded && result.data) {
                    this.handleSuccessfulTokenLogin(
                      result.data,
                      tokenResponse,
                      'Google login successful'
                    );
                    
                    // Use AuthFlowService to handle post-login navigation
                    // This ensures checkout context is preserved
                    const navigateToUrl = authFlowService.handlePostLogin();
                    this.router.navigateByUrl(navigateToUrl);
                    
                    return {
                      user: this.currentUser()!,
                      message: 'Google login successful',
                    };
                  } else {
                    throw this.createAuthError(
                      result.message || 'Failed to fetch user data',
                      result.errors || []
                    );
                  }
                })
              )
            )
          );
        }),
        catchError((err) => throwError(() => this.handleError(err))),
        finalize(() => this.setLoading(false))
      );
  }

  /**
   * Get current user from API
   */
  getCurrentUser(): Observable<any> {
    const token = this.getStoredToken();
    if (!token) {
      return throwError(() =>
        this.createAuthError('No authentication token found', [])
      );
    }

    const headers = new HttpHeaders({
      Authorization: `Bearer ${token}`,
      'Content-Type': 'application/json',
    });

    return this.http
      .get(`${this.apiUrl}/api/auth/me`, { headers })
      .pipe(catchError((error) => this.handleError(error)));
  }

  /**
   * Exchange Google authorization code for tokens
   */
  private exchangeGoogleCodeForToken(code: string): Observable<TokenResponse> {
    if (!isPlatformBrowser(this.platformId)) {
      return throwError(() =>
        this.createAuthError(
          'Token exchange only available in browser environment',
          []
        )
      );
    }

    const codeVerifier = localStorage.getItem('oauth_code_verifier');
    if (!codeVerifier) {
      return throwError(() =>
        this.createAuthError('Missing code verifier for PKCE exchange', [])
      );
    }

    const body = createOAuthParams(OAuthGrantType.AuthorizationCode, {
      code,
      codeVerifier,
    });
    const headers = new HttpHeaders({
      'Content-Type': 'application/x-www-form-urlencoded',
    });

    // Use authority + tokenEndpoint for APIM compatibility
    const authority = environment.oauth.authority || this.apiUrl;
    const tokenEndpoint = environment.oauth.tokenEndpoint || '/connect/token';
    const tokenUrl = `${authority}${tokenEndpoint}`;

    return this.http
      .post<TokenResponse>(tokenUrl, body.toString(), {
        headers,
      })
      .pipe(
        tap((response) => {
          const expiresIn = response.expires_in || 3600;
          this.storeTokenWithExpiry(response.access_token, expiresIn);
          if (response.id_token)
            localStorage.setItem('id_token', response.id_token);
          if (response.refresh_token)
            this.storeRefreshToken(response.refresh_token);
          localStorage.removeItem('oauth_code_verifier');
          this.scheduleTokenRefresh();
        }),
        catchError((error) =>
          this.handleError(
            this.createAuthError(
              'Failed to exchange Google code for token',
              error.errors || []
            )
          )
        )
      );
  }

  /**
   * Call OpenIddict /connect/token endpoint to get JWT tokens
   */
  private getTokenFromOpenIddict(
    username: string,
    password: string
  ): Observable<any> {
    const body = createOAuthParams(OAuthGrantType.Password, {
      username,
      password,
    });
    const headers = new HttpHeaders({
      'Content-Type': 'application/x-www-form-urlencoded',
    });

    // Use authority + tokenEndpoint for APIM compatibility
    const authority = environment.oauth.authority || this.apiUrl;
    const tokenEndpoint = environment.oauth.tokenEndpoint || '/connect/token';
    const tokenUrl = `${authority}${tokenEndpoint}`;

    return this.http
      .post(tokenUrl, body.toString(), { headers })
      .pipe(
        catchError((error) => {
          throw this.createAuthError('Failed to obtain access token', [
            'Token request failed',
          ]);
        })
      );
  }

  /**
   * Refresh authentication token
   */
  refreshToken(): Observable<TokenResponse> {
    if (!isPlatformBrowser(this.platformId)) {
      return throwError(() =>
        this.createAuthError(
          'Token refresh only available in browser environment',
          []
        )
      );
    }

    const refreshToken = localStorage.getItem(this.REFRESH_TOKEN_KEY);
    if (!refreshToken) {
      return throwError(() =>
        this.createAuthError('No refresh token found', [])
      );
    }

    const body = createOAuthParams(OAuthGrantType.RefreshToken, {
      refreshToken,
    });
    const headers = new HttpHeaders({
      'Content-Type': 'application/x-www-form-urlencoded',
    });

    // Use authority + tokenEndpoint for APIM compatibility
    const authority = environment.oauth.authority || this.apiUrl;
    const tokenEndpoint = environment.oauth.tokenEndpoint || '/connect/token';
    const tokenUrl = `${authority}${tokenEndpoint}`;

    return this.http
      .post<TokenResponse>(tokenUrl, body.toString(), {
        headers,
      })
      .pipe(
        tap((response) => {
          const expiresIn = response.expires_in || 3600;
          this.storeTokenWithExpiry(response.access_token, expiresIn);
          if (response.id_token)
            localStorage.setItem('id_token', response.id_token);
          if (response.refresh_token)
            this.storeRefreshToken(response.refresh_token);
          this.scheduleTokenRefresh();
        }),
        catchError((error) =>
          this.handleError(
            this.createAuthError('Failed to refresh token', error.errors || [])
          )
        )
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

    const accessToken = tokenResponse.access_token;
    const refreshToken = tokenResponse.refresh_token;
    const expiresIn = tokenResponse.expires_in || 3600; // Default to 1 hour

    const authUser = this.mapUserDtoToAuthUser(userData);

    this.storeTokenWithExpiry(accessToken, expiresIn);
    if (refreshToken) {
      this.storeRefreshToken(refreshToken);
    }
    this.storeUser(authUser);

    this.updateAuthState({
      user: authUser,
      isAuthenticated: true,
      token: accessToken,
    });
    
    this.scheduleTokenRefresh();
  }

  /**
   * Store refresh token
   */
  private storeRefreshToken(refreshToken: string): void {
    if (isPlatformBrowser(this.platformId)) {
      localStorage.setItem(this.REFRESH_TOKEN_KEY, refreshToken);
    }
  }

  /**
   * Logout user
   */
  logout(): Observable<void> {
    this.setLoading(true);

    const token = this.getStoredToken();
    if (!token) {
      return throwError(() =>
        this.createAuthError('No authentication token found', [])
      );
    }

    const headers = new HttpHeaders({
      Authorization: `Bearer ${token}`,
      'Content-Type':'application/x-www-form-urlencoded',
    });


    return this.authClient.logoutWithCustomHeader(headers).pipe(
      tap(() => {
        this.handleLogout();
      }),
      map(() => void 0),
      catchError((error) => {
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
        }
        throw this.createAuthError(
          result.message || 'Email confirmation failed',
          result.errors || []
        );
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

    const token = this.getStoredToken();

    return this.authClient.changePassword(command, token).pipe(
      map((result) => {
        if (result.succeeded) {
          return result.message || 'Password changed successfully';
        }
        throw this.createAuthError(
          result.message || 'Password change failed',
          result.errors || []
        );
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
        }
        throw this.createAuthError(
          result.message || 'Password reset request failed',
          result.errors || []
        );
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
        }
        throw this.createAuthError(
          result.message || 'Password reset failed',
          result.errors || []
        );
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
    return of(this.currentUser());
  }

  /**
   * Clear authentication state
   */
  clearAuth(): void {
    this.handleLogout();
  }

  updateAuthState(newState: Partial<AuthState>): void {
    const currentState = this._authState();
    const updatedState = { ...currentState, ...newState };

    this._authState.set(updatedState);

    this._currentUser$.next(updatedState.user);
    this._isAuthenticated$.next(updatedState.isAuthenticated);
    this._isLoading$.next(updatedState.isLoading);
  }

  private setLoading(loading: boolean): void {
    this.updateAuthState({ isLoading: loading });
  }

  private handleSuccessfulLogin(user: AuthUser | null, message: string): void {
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
    const token = 'mock-jwt-token';

    this.storeToken(token);
    this.storeUser(authUser);

    this.updateAuthState({
      user: authUser,
      isAuthenticated: true,
      token,
    });
  }

  private handleLogout(): void {
    this.clearRefreshTimer();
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

    return throwError(() => authError);
  }

  private storeToken(token: string): void {
    if (isPlatformBrowser(this.platformId)) {
      localStorage.setItem(this.TOKEN_KEY, token);
    }
  }

  /**
   * Store token with expiry information
   */
  private storeTokenWithExpiry(token: string, expiresInSeconds: number): void {
    if (isPlatformBrowser(this.platformId)) {
      localStorage.setItem(this.TOKEN_KEY, token);
      
      // Calculate expiry time
      const now = new Date();
      const expiry = new Date(now.getTime() + (expiresInSeconds * 1000));
      localStorage.setItem(this.TOKEN_EXPIRY_KEY, expiry.toISOString());
      
    }
  }

  private getStoredToken(): string | null {
    if (isPlatformBrowser(this.platformId)) {
      return localStorage.getItem(this.TOKEN_KEY);
    }
    return null;
  }

  storeUser(user: AuthUser): void {
    if (isPlatformBrowser(this.platformId)) {
      localStorage.setItem(this.USER_KEY, JSON.stringify(user));
    }
  }

  private getStoredUser(): AuthUser | null {
    if (isPlatformBrowser(this.platformId)) {
      const userData = localStorage.getItem(this.USER_KEY);
      if (userData) {
        try {
          const parsed = JSON.parse(userData);
          return {
            ...parsed,
            createdAt: new Date(parsed.createdAt),
            lastLoginAt: parsed.lastLoginAt
              ? new Date(parsed.lastLoginAt)
              : undefined,
          };
        } catch (error) {
          return null;
        }
      }
    }
    return null;
  }

  private getAuthHeaders(): HttpHeaders {
    const token = this.getStoredToken();
    return new HttpHeaders({
      Authorization: `Bearer ${token}`,
      'Content-Type': 'application/json',
    });
  }

  private clearStoredData(): void {
    if (isPlatformBrowser(this.platformId)) {
      localStorage.removeItem(this.TOKEN_KEY);
      localStorage.removeItem(this.USER_KEY);
      localStorage.removeItem(this.REFRESH_TOKEN_KEY);
      localStorage.removeItem(this.TOKEN_EXPIRY_KEY);
      localStorage.removeItem('oauth_state');
      localStorage.removeItem('oauth_code_verifier');
      localStorage.removeItem('return_url');
      localStorage.removeItem('id_token');
    }
  }

  getToken(): string | null {
    const stateToken = this._authState().token;
    const storedToken = this.getStoredToken();
    const finalToken = stateToken || storedToken;
    
    return finalToken;
  }

  hasValidToken(): boolean {
    const token = this.getToken();
    if (!token) {
      return false;
    }
    
    // Check if token is expired
    if (this.isTokenExpired()) {
      return false;
    }
    
    return true;
  }

  /**
   * Get time until token expires (in milliseconds)
   */
  getTimeUntilExpiry(): number {
    if (!isPlatformBrowser(this.platformId)) {
      return 0;
    }
    
    const expiryStr = localStorage.getItem(this.TOKEN_EXPIRY_KEY);
    if (!expiryStr) {
      return 0;
    }
    
    const expiry = new Date(expiryStr);
    const now = new Date();
    return Math.max(0, expiry.getTime() - now.getTime());
  }
}
