import { Component, OnInit, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, Router } from '@angular/router';
import { Subject, takeUntil } from 'rxjs';
import { OrderService } from '../../../../core/services/order.service';
import { OrderDto } from '../../../../api/order-client';

@Component({
  selector: 'app-order-detail',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './order-detail.component.html',
  styleUrls: ['./order-detail.component.css', './order-detail-payment-styles.css']
})
export class OrderDetailComponent implements OnInit, OnDestroy {
  order: OrderDto | null = null;
  isLoading = true;
  errorMessage = '';
  isPolling = false;

  private destroy$ = new Subject<void>();

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private orderService: OrderService
  ) {}

  ngOnInit(): void {
    const orderId = this.route.snapshot.paramMap.get('id');
    if (!orderId) {
      this.errorMessage = 'Order ID not found';
      this.isLoading = false;
      return;
    }

    this.loadOrder(orderId);
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  private loadOrder(orderId: string): void {
    this.isLoading = true;
    this.errorMessage = '';

    this.orderService.getOrder(orderId)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (order) => {
          this.order = order;
          this.isLoading = false;

          // Start polling if order is waiting for payment confirmation
          if (order.status === 'PendingPayment' || order.status === 'Pending') {
            this.startPolling(orderId);
          }
        },
        error: (error) => {
          console.error('Failed to load order:', error);
          this.errorMessage = error?.error?.message || 'Failed to load order details';
          this.isLoading = false;
        }
      });
  }

  private startPolling(orderId: string): void {
    if (this.isPolling) {
      return;
    }

    this.isPolling = true;

    this.orderService.pollOrderUntilComplete(orderId)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (order) => {
          if (order) {
            this.order = order;

            // Stop polling when status changes from pending states
            if (order.status !== 'PendingPayment' && order.status !== 'Pending') {
              this.isPolling = false;
            }
          }
        },
        error: (error) => {
          console.error('Polling error:', error);
          this.isPolling = false;
        },
        complete: () => {
          this.isPolling = false;
        }
      });
  }

  formatPrice(price: number | undefined, currency: string | undefined): string {
    if (!price || !currency) return 'N/A';
    const currencySymbol = currency === 'USD' ? '$' : currency;
    return `${currencySymbol}${price.toFixed(2)}`;
  }

  formatDate(date: Date | undefined): string {
    if (!date) return 'N/A';
    return new Date(date).toLocaleString();
  }

  getStatusClass(status: string | undefined): string {
    switch (status) {
      case 'Paid':
      case 'Completed':
        return 'status-completed';
      case 'Failed':
        return 'status-failed';
      case 'PendingPayment':
      case 'Pending':
        return 'status-pending';
      case 'Refunded':
        return 'status-refunded';
      case 'Processing':
        return 'status-processing';
      default:
        return 'status-default';
    }
  }

  getStatusDisplayText(status: string | undefined): string {
    switch (status) {
      case 'PendingPayment':
        return 'Pending Payment';
      case 'Paid':
        return 'Paid';
      case 'Completed':
        return 'Completed';
      case 'Failed':
        return 'Payment Failed';
      case 'Refunded':
        return 'Refunded';
      case 'Pending':
        return 'Processing';
      default:
        return status || 'Unknown';
    }
  }

  canRetryPayment(): boolean {
    return this.order?.status === 'Failed' && !!this.order.price && this.order.price > 0;
  }

  retryPayment(): void {
    if (!this.order || !this.canRetryPayment()) {
      return;
    }

    // Navigate back to cart or directly to payment
    // For simplicity, navigate to cart with item already in place
    this.router.navigate(['/cart']);
  }

  backToCatalog(): void {
    this.router.navigate(['/catalog']);
  }
}
