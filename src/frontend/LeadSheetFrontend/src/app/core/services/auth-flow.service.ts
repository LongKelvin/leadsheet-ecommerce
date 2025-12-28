import { Injectable, inject } from '@angular/core';
import { Router } from '@angular/router';
/**
 * Centralized service for authentication flow logic.
 * Handles post-login continuation, cart restoration, and checkout resumption.
 */
@Injectable({
  providedIn: 'root'
})
export class AuthFlowService {
  private readonly router = inject(Router);
  // Storage keys
  private readonly AUTH_RETURN_URL = 'auth:returnUrl';
  private readonly AUTH_REASON = 'auth:reason';
  private readonly CHECKOUT_INTENT = 'checkout:intent';
  private readonly PENDING_CHECKOUT = 'pendingCheckout';
  /**
   * Redirect to login with context preservation.
   * 
   * @param returnUrl - URL to return to after login
   * @param reason - Why login is required (existing_account | auth_required | session_expired)
   * @param email - Optional email to pre-fill
   * @param message - Optional custom message
   */
  redirectToLogin(
    returnUrl: string,
    reason: 'existing_account' | 'auth_required' | 'session_expired',
    email?: string,
    message?: string
  ): void {
    // Persist returnUrl and reason
    localStorage.setItem(this.AUTH_RETURN_URL, returnUrl);
    localStorage.setItem(this.AUTH_REASON, reason);
    const queryParams: any = {
      returnUrl,
      reason
    };
    if (email) {
      queryParams.email = email;
    }
    if (message) {
      queryParams.message = message;
    }
    this.router.navigate(['/auth/login'], { queryParams });
  }
  /**
   * Set checkout intent (used when redirecting from checkout flow).
   */
  setCheckoutIntent(intent: 'create_order' | 'resume_payment'): void {
    localStorage.setItem(this.CHECKOUT_INTENT, intent);
    }
  /**
   * Get checkout intent if exists.
   */
  getCheckoutIntent(): string | null {
    return localStorage.getItem(this.CHECKOUT_INTENT);
  }
  /**
   * Clear checkout intent.
   */
  clearCheckoutIntent(): void {
    localStorage.removeItem(this.CHECKOUT_INTENT);
  }
  /**
   * Handle post-login flow.
   * Called after successful login (password or Google).
   * 
   * @returns The URL to navigate to
   */
  handlePostLogin(): string {
    const returnUrl = localStorage.getItem(this.AUTH_RETURN_URL) || '/home';
    const reason = localStorage.getItem(this.AUTH_REASON);
    const checkoutIntent = this.getCheckoutIntent();

    console.log('[AuthFlow] Post-login:', {
      returnUrl,
      reason,
      checkoutIntent,
      hasPendingCheckout: !!localStorage.getItem(this.PENDING_CHECKOUT)
    });

    // Clear auth context
    localStorage.removeItem(this.AUTH_RETURN_URL);
    localStorage.removeItem(this.AUTH_REASON);

    // If there's a checkout intent, we'll navigate to the returnUrl
    // Cart restoration happens automatically in the cart component's ngOnInit
    if (checkoutIntent === 'create_order' && returnUrl.includes('cart')) {
      console.log('[AuthFlow] Redirecting to cart for checkout continuation');
      return returnUrl;
    }

    // For other cases, just go to the returnUrl
    console.log('[AuthFlow] Redirecting to:', returnUrl);
    return returnUrl;
  }
  /**
   * Get user-friendly message for login reason.
   */
  getMessageForReason(reason: string, email?: string): string {
    switch (reason) {
      case 'existing_account':
        return email 
          ? `An account with email "${email}" already exists. Please sign in to continue your order.`
          : 'An account with this email already exists. Please sign in to continue your order.';
      case 'auth_required':
        return 'Please sign in to access this page.';
      case 'session_expired':
        return 'Your session has expired. Please sign in again.';
      default:
        return 'Please sign in to continue.';
    }
  }
  /**
   * Save pending checkout context.
   */
  savePendingCheckout(checkoutData: {
    leadsheetId: string;
    price: number;
    currency: string;
    email?: string;
    fullName?: string;
  }): void {
    const pendingCheckout = {
      ...checkoutData,
      timestamp: Date.now()
    };
    localStorage.setItem(this.PENDING_CHECKOUT, JSON.stringify(pendingCheckout));
    this.setCheckoutIntent('create_order');
    }
  /**
   * Get pending checkout if exists and not expired.
   */
  getPendingCheckout(): any | null {
    const pendingCheckoutStr = localStorage.getItem(this.PENDING_CHECKOUT);
    if (!pendingCheckoutStr) {
      return null;
    }
    try {
      const pendingCheckout = JSON.parse(pendingCheckoutStr);
      // Check if expired (24 hours)
      const hoursSinceCheckout = (Date.now() - pendingCheckout.timestamp) / (1000 * 60 * 60);
      if (hoursSinceCheckout > 24) {
        this.clearPendingCheckout();
        return null;
      }
      return pendingCheckout;
    } catch (error) {
      this.clearPendingCheckout();
      return null;
    }
  }
  /**
   * Clear pending checkout.
   */
  clearPendingCheckout(): void {
    localStorage.removeItem(this.PENDING_CHECKOUT);
    this.clearCheckoutIntent();
  }
}
