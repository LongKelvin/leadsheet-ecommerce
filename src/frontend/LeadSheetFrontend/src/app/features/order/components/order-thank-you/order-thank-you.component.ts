import { Component, OnInit, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Subject, takeUntil, interval, switchMap, takeWhile, tap, catchError, of } from 'rxjs';
import { OrderService } from '../../../../core/services/order.service';
import { OrderDto } from '../../../../api/order-client';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../../../environments/environment';

@Component({
  selector: 'app-order-thank-you',
  standalone: true,
  imports: [CommonModule, RouterLink],
  templateUrl: './order-thank-you.component.html',
  styleUrls: ['./order-thank-you.component.css']
})
export class OrderThankYouComponent implements OnInit, OnDestroy {
  order: OrderDto | null = null;
  isLoading = true;
  errorMessage = '';
  isPolling = false;
  isResending = false;
  resendSuccess = false;
  resendError = '';

  private destroy$ = new Subject<void>();
  private orderId: string = '';

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private orderService: OrderService,
    private http: HttpClient
  ) {}

  ngOnInit(): void {
    this.orderId = this.route.snapshot.paramMap.get('orderId') || '';
    if (!this.orderId) {
      this.errorMessage = 'Order ID not found';
      this.isLoading = false;
      return;
    }

    this.loadOrder();
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  private loadOrder(): void {
    this.isLoading = true;
    this.errorMessage = '';

    this.orderService.getOrder(this.orderId)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (order) => {
          this.order = order;
          this.isLoading = false;

          // Start polling if order is still pending
          if (order.status === 'PendingPayment' || order.status === 'Pending') {
            this.startPolling();
          }
        },
        error: (error) => {
          this.errorMessage = error?.error?.message || 'Failed to load order details';
          this.isLoading = false;
        }
      });
  }

  private startPolling(): void {
    if (this.isPolling) return;

    this.isPolling = true;
    let attempts = 0;
    const maxAttempts = 30;

    interval(2000).pipe(
      takeUntil(this.destroy$),
      switchMap(() => this.orderService.getOrder(this.orderId)),
      tap(order => {
        attempts++;
        if (order) {
          this.order = order;
        }
      }),
      takeWhile((order) => {
        const shouldContinue = (order?.status === 'Pending' || order?.status === 'PendingPayment') && attempts < maxAttempts;
        return shouldContinue;
      }, true),
      catchError(() => of(null))
    ).subscribe({
      complete: () => {
        this.isPolling = false;
      }
    });
  }

  resendDownloadLinks(): void {
    if (this.isResending || !this.order) return;

    this.isResending = true;
    this.resendSuccess = false;
    this.resendError = '';

    const url = `${environment.apiUrl}/api/orders/${this.orderId}/resend-download-links`;

    this.http.post<{ message: string }>(url, {})
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (response) => {
          this.isResending = false;
          this.resendSuccess = true;
          // Clear success message after 5 seconds
          setTimeout(() => this.resendSuccess = false, 5000);
        },
        error: (error) => {
          this.isResending = false;
          if (error.status === 429) {
            this.resendError = 'Please wait before requesting another resend.';
          } else {
            this.resendError = error?.error?.error || 'Failed to resend download links. Please try again.';
          }
          // Clear error after 5 seconds
          setTimeout(() => this.resendError = '', 5000);
        }
      });
  }

  formatPrice(price: number | undefined, currency: string | undefined): string {
    if (price === undefined || price === null) return 'N/A';
    const currencySymbol = currency === 'USD' ? '$' : (currency || '$');
    return `${currencySymbol}${price.toFixed(2)}`;
  }

  formatDate(date: Date | undefined): string {
    if (!date) return 'N/A';
    return new Date(date).toLocaleString();
  }

  get isPaid(): boolean {
    return this.order?.status === 'Paid' || this.order?.status === 'Completed';
  }

  get isPending(): boolean {
    return this.order?.status === 'PendingPayment' || this.order?.status === 'Pending';
  }

  get isFailed(): boolean {
    return this.order?.status === 'Failed';
  }

  get buyerEmail(): string {
    // Extract email from order if available, otherwise show placeholder
    return this.order?.userEmail || 'your email address';
  }

  browseCatalog(): void {
    this.router.navigate(['/catalog']);
  }

  viewOrderDetails(): void {
    this.router.navigate(['/orders', this.orderId]);
  }

  retryPayment(): void {
    this.router.navigate(['/cart']);
  }
}
