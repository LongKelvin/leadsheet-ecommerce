import { Component, OnInit, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { ReactiveFormsModule, FormBuilder, FormGroup, Validators } from '@angular/forms';
import { Subject, takeUntil } from 'rxjs';
import { OrderService } from '../../../../core/services/order.service';
import { CartItem } from '../../../../core/models/order.models';
import { CreateOrderRequest } from '../../../../api/order-client';
import { AuthService } from '../../../../core/services/auth.service';
import { AuthFlowService } from '../../../../core/services/auth-flow.service';

@Component({
  selector: 'app-cart',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './cart.component.html',
  styleUrls: ['./cart.component.css']
})
export class CartComponent implements OnInit, OnDestroy {
  cartItem: CartItem | null = null;
  isSubmitting = false;
  errorMessage = '';
  isAuthenticated = false;
  showCheckoutForm = false;
  showSignInPrompt = false;

  checkoutForm: FormGroup;

  private destroy$ = new Subject<void>();

  constructor(
    private orderService: OrderService,
    private authService: AuthService,
    private authFlowService: AuthFlowService,
    private router: Router,
    private fb: FormBuilder
  ) {
    // Initialize checkout form
    this.checkoutForm = this.fb.group({
      email: ['', [Validators.required, Validators.email]],
      fullName: ['', [Validators.required, Validators.minLength(2)]],
      confirmEmail: [false]
    });
  }

  ngOnInit(): void {
    // Subscribe to cart items
    this.orderService.cartItem$
      .pipe(takeUntil(this.destroy$))
      .subscribe(item => {
        this.cartItem = item;
      });

    // Subscribe to auth state
    this.authService.isAuthenticated$
      .pipe(takeUntil(this.destroy$))
      .subscribe(isAuth => {
        this.isAuthenticated = isAuth;
        if (isAuth) {
          // Pre-fill form with user data if authenticated
          const user = this.authService.currentUser();
          if (user) {
            this.checkoutForm.patchValue({
              email: user.email,
              fullName: `${user.firstName} ${user.lastName}`.trim() || user.email,
              confirmEmail: false
            });
          }
          
          // Check for pending checkout from localStorage (after login redirect)
          this.restorePendingCheckout();
        }
      });
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  formatPrice(price: number, currency: string): string {
    const currencySymbol = currency === 'USD' ? '$' : currency;
    return `${currencySymbol}${price.toFixed(2)}`;
  }

  getTotalPrice(): number {
    return this.cartItem?.price || 0;
  }

  removeFromCart(): void {
    this.orderService.clearCart();
    this.showCheckoutForm = false;
    this.showSignInPrompt = false;
  }

  /**
   * Initiate checkout - show form or sign-in prompt based on auth state
   */
  initiateCheckout(): void {
    if (this.isAuthenticated) {
      // Authenticated users go straight to checkout with pre-filled form
      this.showCheckoutForm = true;
      this.showSignInPrompt = false;
    } else {
      // Anonymous users see sign-in prompt first
      this.showSignInPrompt = true;
      this.showCheckoutForm = false;
    }
  }

  /**
   * User chooses to sign in
   */
  goToSignIn(): void {
    // Save current route to return after sign-in
    this.router.navigate(['/auth/login'], {
      queryParams: { returnUrl: '/cart' }
    });
  }

  /**
   * User chooses to continue as guest
   */
  continueAsGuest(): void {
    this.showSignInPrompt = false;
    this.showCheckoutForm = true;
    // Clear form for guest entry
    this.checkoutForm.patchValue({
      email: '',
      fullName: '',
      confirmEmail: false
    });
  }

  /**
   * Cancel checkout and return to cart
   */
  cancelCheckout(): void {
    this.showCheckoutForm = false;
    this.showSignInPrompt = false;
    this.errorMessage = '';
  }

  /**
   * Process checkout with form data
   */
  checkout(): void {
    if (!this.cartItem || this.isSubmitting) {
      return;
    }

    // Validate form
    if (!this.checkoutForm.valid) {
      this.errorMessage = 'Please fill in all required fields correctly.';
      Object.keys(this.checkoutForm.controls).forEach(key => {
        this.checkoutForm.get(key)?.markAsTouched();
      });
      return;
    }

    this.isSubmitting = true;
    this.errorMessage = '';

    const formValue = this.checkoutForm.value;
    const currentUser = this.authService.currentUser();

    // Determine if user wants to use a different email for delivery
    const isAnonymousUser = !this.isAuthenticated;
    const userEmail = formValue.email;
    const userFullName = formValue.fullName;

    // Create order request with form data
    const orderRequest = new CreateOrderRequest({
      leadSheetId: this.cartItem.leadsheetId,
      price: this.cartItem.price,
      currency: this.cartItem.currency,
      userEmail: userEmail,
      userFullName: userFullName,
      isAnonymousUser: isAnonymousUser
    });

    this.orderService.createOrder(orderRequest)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (response) => {
          this.orderService.clearCart();

          // CRITICAL: Check if payment is required
          if (response.clientSecret) {
            // PAID ORDER: Navigate to payment page with clientSecret
            this.router.navigate(['/checkout/payment', response.orderId], {
              queryParams: { clientSecret: response.clientSecret }
            });
          } else {
            // FREE ORDER: Navigate directly to order detail page
            this.router.navigate(['/orders', response.orderId]);
          }
        },
        error: (error) => {
          // Check if this is a 409 Conflict (user already exists)
          if (error.status === 409 && error.error?.requiresLogin) {
            // User account exists, redirect to login with context
            this.handleExistingUserRedirect(userEmail, userFullName);
          } else {
            this.errorMessage = error?.error?.message || 'Failed to create order. Please try again.';
            this.isSubmitting = false;
          }
        }
      });
  }

  /**
   * Handle redirect when user account already exists (409 Conflict).
   * Save pending checkout context and redirect to login.
   */
  private handleExistingUserRedirect(email: string, fullName: string): void {
    if (!this.cartItem) return;

    // Save pending checkout using AuthFlowService
    this.authFlowService.savePendingCheckout({
      leadsheetId: this.cartItem.leadsheetId,
      price: this.cartItem.price,
      currency: this.cartItem.currency,
      email: email,
      fullName: fullName
    });

    // Redirect to login with reason and context
    this.authFlowService.redirectToLogin(
      '/cart',
      'existing_account',
      email,
      'You already have an account with us. Please sign in to complete your purchase.'
    );
  }

  /**
   * Restore pending checkout after user returns from login.
   * This ensures the user continues where they left off.
   */
  private restorePendingCheckout(): void {
    const pendingCheckout = this.authFlowService.getPendingCheckout();
    
    if (!pendingCheckout) {
      console.log('[Cart] No pending checkout to restore');
      return;
    }

    console.log('[Cart] Restoring pending checkout:', pendingCheckout);

    // Restore cart with pending order
    const cartItem: CartItem = {
      leadsheetId: pendingCheckout.leadsheetId,
      title: 'Pending Order', // Will be loaded from cart state
      composer: '', // Will be loaded from cart state
      price: pendingCheckout.price,
      currency: pendingCheckout.currency,
      licenseType: 'personal' // Default license type
    };

    // Only restore if cart is empty
    if (!this.cartItem) {
      console.log('[Cart] Adding pending item to cart');
      this.orderService.addToCart(cartItem);
    } else {
      console.log('[Cart] Cart already has items, not overwriting');
    }

    // Pre-fill form with pending checkout data
    this.checkoutForm.patchValue({
      email: pendingCheckout.email || '',
      fullName: pendingCheckout.fullName || '',
      confirmEmail: false
    });

    // Show checkout form automatically
    this.showCheckoutForm = true;
    this.showSignInPrompt = false;

    console.log('[Cart] Checkout form displayed, clearing pending checkout');
    
    // Clear pending checkout
    this.authFlowService.clearPendingCheckout();
  }

  continueShopping(): void {
    this.router.navigate(['/catalog']);
  }
}
