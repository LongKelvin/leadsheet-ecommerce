import { Injectable, ComponentRef, ApplicationRef, Injector, createComponent, EnvironmentInjector } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';
import { ToastData, ToastType, ToastPosition } from '../../shared/models/message-box.models';
import { ToastComponent } from '../../shared/components/toast/toast.component';

@Injectable({
  providedIn: 'root'
})
export class NotificationService {
  private activeToasts: ComponentRef<ToastComponent>[] = [];

  constructor(
    private snackBar: MatSnackBar,
    private appRef: ApplicationRef,
    private injector: Injector
  ) {}

  /**
   * Legacy MatSnackBar methods for backward compatibility
   */
  showSuccess(message: string): void {
    this.snackBar.open(message, 'Close', {
      duration: 8000,
      panelClass: ['success-snackbar']
    });
  }

  showError(message: string): void {
    this.snackBar.open(message, 'Close', {
      duration: 8000,
      panelClass: ['error-snackbar']
    });
  }

  /**
   * New enhanced toast methods
   */
  success(message: string, title?: string, duration: number = 5000): void {
    this.showToast({
      message,
      title,
      type: 'success',
      duration,
      position: 'top-right'
    });
  }

  error(message: string, title?: string, duration: number = 8000): void {
    this.showToast({
      message,
      title,
      type: 'error',
      duration,
      position: 'top-right'
    });
  }

  warning(message: string, title?: string, duration: number = 6000): void {
    this.showToast({
      message,
      title,
      type: 'warning',
      duration,
      position: 'top-right'
    });
  }

  info(message: string, title?: string, duration: number = 5000): void {
    this.showToast({
      message,
      title,
      type: 'info',
      duration,
      position: 'top-right'
    });
  }

  /**
   * Show a custom toast with full configuration
   */
  showToast(data: ToastData): void {
    // Create the component
    const componentRef = createComponent(ToastComponent, {
      environmentInjector: this.injector.get(EnvironmentInjector)
    });

    // Set the data
    (componentRef.instance as ToastComponent).data = data;

    // Subscribe to close event
    (componentRef.instance as ToastComponent).closed.subscribe(() => {
      this.removeToast(componentRef);
    });

    // Add to the DOM
    this.appRef.attachView(componentRef.hostView);
    const domElement = (componentRef.hostView as any).rootNodes[0] as HTMLElement;

    // Position the toast
    this.positionToast(domElement, data.position || 'top-right');

    document.body.appendChild(domElement);

    // Keep track of active toasts
    this.activeToasts.push(componentRef);

    // Auto-remove after duration
    if (data.duration && data.duration > 0) {
      setTimeout(() => {
        this.removeToast(componentRef);
      }, data.duration);
    }
  }

  /**
   * Remove a specific toast
   */
  private removeToast(componentRef: ComponentRef<ToastComponent>): void {
    const index = this.activeToasts.indexOf(componentRef);
    if (index > -1) {
      this.activeToasts.splice(index, 1);
    }

    this.appRef.detachView(componentRef.hostView);
    componentRef.destroy();

    // Reposition remaining toasts
    this.repositionToasts();
  }

  /**
   * Clear all toasts
   */
  clearAllToasts(): void {
    this.activeToasts.forEach(toast => {
      this.appRef.detachView(toast.hostView);
      toast.destroy();
    });
    this.activeToasts = [];
  }

  /**
   * Position toast based on configured position
   */
  private positionToast(element: HTMLElement, position: ToastPosition): void {
    element.style.position = 'fixed';
    element.style.zIndex = '10000';

    switch (position) {
      case 'top-right':
        element.style.top = '20px';
        element.style.right = '20px';
        break;
      case 'top-left':
        element.style.top = '20px';
        element.style.left = '20px';
        break;
      case 'top-center':
        element.style.top = '20px';
        element.style.left = '50%';
        element.style.transform = 'translateX(-50%)';
        break;
      case 'bottom-right':
        element.style.bottom = '20px';
        element.style.right = '20px';
        break;
      case 'bottom-left':
        element.style.bottom = '20px';
        element.style.left = '20px';
        break;
      case 'bottom-center':
        element.style.bottom = '20px';
        element.style.left = '50%';
        element.style.transform = 'translateX(-50%)';
        break;
    }
  }

  /**
   * Reposition toasts after one is removed
   */
  private repositionToasts(): void {
    const positions: { [key: string]: number } = {
      'top-right': 20,
      'top-left': 20,
      'top-center': 20,
      'bottom-right': 20,
      'bottom-left': 20,
      'bottom-center': 20
    };

    this.activeToasts.forEach(toast => {
      const element = (toast.hostView as any).rootNodes[0] as HTMLElement;
      const data = (toast.instance as ToastComponent).data;
      const position = data.position || 'top-right';

      if (position.startsWith('top-')) {
        element.style.top = `${positions[position]}px`;
        positions[position] += element.offsetHeight + 10;
      } else {
        element.style.bottom = `${positions[position]}px`;
        positions[position] += element.offsetHeight + 10;
      }
    });
  }
}
