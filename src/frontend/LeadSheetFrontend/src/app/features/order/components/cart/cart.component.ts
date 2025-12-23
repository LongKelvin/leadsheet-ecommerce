import { Component, OnInit, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { ReactiveFormsModule, FormBuilder, FormGroup, Validators } from '@angular/forms';
import { Subject, takeUntil } from 'rxjs';
import { OrderService } from '../../../../core/services/order.service';
import { CartItem } from '../../../../core/models/order.models';
import { CreateOrderRequest } from '../../../../api/order-client';
import { AuthService } from '../../../../core/services/auth.service';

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
          console.error('Order creation failed:', error);
          this.errorMessage = error?.error?.message || 'Failed to create order. Please try again.';
          this.isSubmitting = false;
        }
      });
  }

  continueShopping(): void {
    this.router.navigate(['/catalog']);
  }
}
