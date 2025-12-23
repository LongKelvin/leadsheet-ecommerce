import { Injectable } from '@angular/core';
import { loadStripe, Stripe, StripeElements, StripePaymentElement } from '@stripe/stripe-js';
import { environment } from '../../../environments/environment';

/**
 * Payment Service - Stripe Integration
 *
 * STRICT RULES:
 * - Only uses Stripe.js (client-side library)
 * - Only uses clientSecret from backend
 * - Never creates PaymentIntents
 * - Never stores secret keys
 * - Never assumes payment success
 */
@Injectable({
  providedIn: 'root'
})
export class PaymentService {
  private stripePromise: Promise<Stripe | null>;
  private stripe: Stripe | null = null;

  constructor() {
    // Load Stripe.js once on service initialization
    this.stripePromise = loadStripe(environment.stripePublicKey);
  }

  /**
   * Get Stripe instance (lazy initialization)
   */
  private async getStripe(): Promise<Stripe | null> {
    if (!this.stripe) {
      this.stripe = await this.stripePromise;
    }
    return this.stripe;
  }

  /**
   * Create Stripe Elements for payment UI
   *
   * @param clientSecret - Payment client secret from backend
   * @returns StripeElements instance
   */
  async createElements(clientSecret: string): Promise<StripeElements | null> {
    const stripe = await this.getStripe();
    if (!stripe) {
      console.error('Stripe failed to load');
      return null;
    }

    // Create elements with appearance customization
    const elements = stripe.elements({
      clientSecret,
      appearance: {
        theme: 'stripe',
        variables: {
          colorPrimary: '#0066cc',
        }
      }
    });

    return elements;
  }

  /**
   * Create Payment Element (card input UI)
   *
   * @param elements - Stripe Elements instance
   * @returns StripePaymentElement
   */
  createPaymentElement(elements: StripeElements): StripePaymentElement {
    const paymentElement = elements.create('payment');
    return paymentElement;
  }

  /**
   * Confirm payment with Stripe
   *
   * IMPORTANT:
   * - Does NOT mark order as paid
   * - Does NOT update order status
   * - Backend updates order via webhook/event
   *
   * @param elements - Stripe Elements instance
   * @param returnUrl - URL to redirect after payment (order detail page)
   * @returns Promise with result (success/error)
   */
  async confirmPayment(
    elements: StripeElements,
    returnUrl: string
  ): Promise<{ success: boolean; error?: string }> {
    const stripe = await this.getStripe();
    if (!stripe) {
      return { success: false, error: 'Stripe not loaded' };
    }

    try {
      const { error } = await stripe.confirmPayment({
        elements,
        confirmParams: {
          return_url: returnUrl
        }
      });

      if (error) {
        // Payment failed (card declined, validation error, etc.)
        console.error('Payment confirmation failed:', error);
        return {
          success: false,
          error: error.message || 'Payment failed'
        };
      }

      // Success: User will be redirected to returnUrl
      // Backend will process webhook and update order status
      return { success: true };
    } catch (err: any) {
      console.error('Unexpected error during payment confirmation:', err);
      return {
        success: false,
        error: 'Unexpected error occurred'
      };
    }
  }

  /**
   * Check if Stripe.js is loaded
   */
  async isStripeLoaded(): Promise<boolean> {
    const stripe = await this.getStripe();
    return stripe !== null;
  }
}
