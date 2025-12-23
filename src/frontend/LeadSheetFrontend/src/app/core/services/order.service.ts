import { Injectable } from '@angular/core';
import { BehaviorSubject, Observable, interval, switchMap, takeWhile, catchError, of, tap, map } from 'rxjs';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import { CartItem, CreateOrderResponse } from '../models/order.models';
import { OrdersApiClient, CreateOrderRequest, OrderDto } from '../../api/order-client';

@Injectable({
  providedIn: 'root'
})
export class OrderService {
  // Local in-memory cart state (single item only)
  private cartItemSubject = new BehaviorSubject<CartItem | null>(null);
  public cartItem$ = this.cartItemSubject.asObservable();

  constructor(
    private ordersClient: OrdersApiClient,
    private http: HttpClient
  ) {}

  // Cart management
  addToCart(item: CartItem): void {
    this.cartItemSubject.next(item);
  }

  getCartItem(): CartItem | null {
    return this.cartItemSubject.value;
  }

  clearCart(): void {
    this.cartItemSubject.next(null);
  }

  /**
   * Create order via API Gateway
   *
   * IMPORTANT:
   * - Returns orderId AND clientSecret (for paid orders only)
   * - clientSecret is null for free orders (price = 0)
   * - Frontend must check clientSecret to determine payment flow
   *
   * @param request Order creation request
   * @returns Observable with orderId and optional clientSecret
   */
  createOrder(request: CreateOrderRequest): Observable<CreateOrderResponse> {
    const url = `${environment.apiUrl}/api/orders`;

    return this.http.post<CreateOrderResponse>(url, request).pipe(
      tap(response => {
        console.log('Order created:', {
          orderId: response.orderId,
          requiresPayment: !!response.clientSecret
        });
      }),
      catchError(error => {
        console.error('Order creation failed:', error);
        throw error;
      })
    );
  }

  getOrder(orderId: string): Observable<OrderDto> {
    return this.ordersClient.getOrderById(orderId);
  }

  // Poll order until status is not Pending
  pollOrderUntilComplete(orderId: string, intervalMs: number = 2000, maxAttempts: number = 30): Observable<OrderDto> {
    let attempts = 0;

    return interval(intervalMs).pipe(
      switchMap(() => this.getOrder(orderId)),
      tap(order => {
        attempts++;
        console.log(`Poll attempt ${attempts}:`, order.status);
      }),
      takeWhile((order) => {
        const shouldContinue = order.status === 'Pending' && attempts < maxAttempts;
        return shouldContinue;
      }, true), // true = include the last value that made condition false
      catchError(error => {
        console.error('Error polling order:', error);
        return of(null as any);
      })
    );
  }

  // Get user orders (paginated)
  getUserOrders(userId: string, page?: number, pageSize?: number): Observable<OrderDto[]> {
    return this.ordersClient.getUserOrders(userId, page, pageSize).pipe(
      map(pagedResult => pagedResult.items || [])
    );
  }
}
