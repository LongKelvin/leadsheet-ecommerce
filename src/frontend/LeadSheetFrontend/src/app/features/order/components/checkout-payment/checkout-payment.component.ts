import { Component, OnInit, OnDestroy, ViewChild, ElementRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, Router } from '@angular/router';
import { Subject, takeUntil } from 'rxjs';
import { StripeElements, StripePaymentElement } from '@stripe/stripe-js';
import { PaymentService } from '../../../../core/services/payment.service';
import { OrderService } from '../../../../core/services/order.service';

/**
 * Checkout Payment Component
 *
 * STRICT RULES:
 * - Only rendered for PAID orders (clientSecret exists)
 * - Uses Stripe Elements for payment UI
 * - Never marks order as paid manually
 * - Backend updates order status via webhook/event
 * - Polls order status after payment confirmation
 */
@Component({
  selector: 'app-checkout-payment',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './checkout-payment.component.html',
  styleUrls: ['./checkout-payment.component.css']
})
export class CheckoutPaymentComponent implements OnInit, OnDestroy {
  @ViewChild('paymentElement', { static: false }) paymentElementRef!: ElementRef;

  orderId: string | null = null;
  clientSecret: string | null = null;

  isLoading = true;
  isProcessing = false;
  errorMessage = '';

  private elements: StripeElements | null = null;
  private paymentElement: StripePaymentElement | null = null;
  private destroy$ = new Subject<void>();

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private paymentService: PaymentService,
    private orderService: OrderService
  ) {}

  async ngOnInit(): Promise<void> {
    // Get orderId from route
    this.orderId = this.route.snapshot.paramMap.get('orderId');

    // Get clientSecret from query params
    this.clientSecret = this.route.snapshot.queryParamMap.get('clientSecret');

    if (!this.orderId || !this.clientSecret) {
      this.errorMessage = 'Missing order information. Please try again.';
      this.isLoading = false;
      return;
    }

    await this.initializeStripeElements();
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  /**
   * Initialize Stripe Elements with clientSecret
   */
  private async initializeStripeElements(): Promise<void> {
    try {
      this.isLoading = true;

      // Check if Stripe is loaded
      const stripeLoaded = await this.paymentService.isStripeLoaded();
      if (!stripeLoaded) {
        this.errorMessage = 'Payment system failed to load. Please refresh the page.';
        this.isLoading = false;
        return;
      }

      // Create Stripe Elements
      this.elements = await this.paymentService.createElements(this.clientSecret!);
      if (!this.elements) {
        this.errorMessage = 'Failed to initialize payment form. Please try again.';
        this.isLoading = false;
        return;
      }

      // Create Payment Element (card input UI)
      this.paymentElement = this.paymentService.createPaymentElement(this.elements);

      // Set isLoading to false FIRST to render the DOM element
      this.isLoading = false;

      // Wait for Angular to render the DOM element, then mount
      setTimeout(() => {
        if (this.paymentElementRef?.nativeElement && this.paymentElement) {
          this.paymentElement.mount(this.paymentElementRef.nativeElement);
        } else {
          this.errorMessage = 'Failed to render payment form. Please refresh the page.';
        }
      }, 100);

    } catch (error: any) {
      console.error('Error initializing Stripe Elements:', error);
      this.errorMessage = 'Payment system error. Please try again.';
      this.isLoading = false;
    }
  }

  /**
   * Handle payment form submission
   *
   * IMPORTANT:
   * - Does NOT mark order as paid
   * - Stripe redirects to returnUrl after success
   * - Backend processes webhook and updates order
   * - Order detail page polls for status update
   */
  async submitPayment(): Promise<void> {
    if (!this.elements || !this.orderId || this.isProcessing) {
      return;
    }

    this.isProcessing = true;
    this.errorMessage = '';

    try {
      // Return URL (order detail page)
      const returnUrl = `${window.location.origin}/orders/${this.orderId}`;

      // Confirm payment with Stripe
      const result = await this.paymentService.confirmPayment(this.elements, returnUrl);

      if (!result.success) {
        // Payment failed (card declined, validation error, etc.)
        this.errorMessage = result.error || 'Payment failed. Please check your card details.';
        this.isProcessing = false;
      }
      // If success, user will be redirected to returnUrl (order detail page)
      // No need to handle success here - Stripe handles redirect

    } catch (error: any) {
      console.error('Payment submission error:', error);
      this.errorMessage = 'Unexpected error. Please try again.';
      this.isProcessing = false;
    }
  }

  /**
   * Cancel payment and return to cart
   */
  cancelPayment(): void {
    this.router.navigate(['/cart']);
  }
}
