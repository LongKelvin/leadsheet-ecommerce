import { Injectable } from '@angular/core';
import { BehaviorSubject, Observable, interval, switchMap, takeWhile, catchError, of, tap, map } from 'rxjs';
import { environment } from '../../../environments/environment';
import { CartItem } from '../models/order.models';
import { OrdersApiClient, CreateOrderRequest, OrderDto, API_BASE_URL } from '../../api/order-client';

@Injectable({
  providedIn: 'root'
})
export class OrderService {
  // Local in-memory cart state (single item only)
  private cartItemSubject = new BehaviorSubject<CartItem | null>(null);
  public cartItem$ = this.cartItemSubject.asObservable();

  constructor(private ordersClient: OrdersApiClient) {}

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

  // Order API calls using generated client
  createOrder(request: CreateOrderRequest): Observable<string> {
    // Returns order ID as string
    return this.ordersClient.createOrder(request);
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
