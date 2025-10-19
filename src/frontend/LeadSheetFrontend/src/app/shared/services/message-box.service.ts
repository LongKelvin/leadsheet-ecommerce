import { Injectable, ComponentRef, ViewContainerRef, ApplicationRef, Injector, createComponent, EnvironmentInjector } from '@angular/core';
import { Subject, Observable } from 'rxjs';
import { MessageBoxData, MessageBoxResult, MessageBoxType, MessageBoxOption } from '../models/message-box.models';
import { MessageBoxComponent } from '../components/message-box/message-box.component';

@Injectable({
  providedIn: 'root'
})
export class MessageBoxService {
  private activeDialogs: ComponentRef<MessageBoxComponent>[] = [];
  private isCreatingDialog: boolean = false;

  constructor(
    private appRef: ApplicationRef,
    private injector: Injector
  ) {}

  /**
   * Show a confirmation dialog
   */
  showConfirm(
    title: string,
    message: string,
    confirmText: string = 'Confirm',
    cancelText: string = 'Cancel'
  ): Observable<MessageBoxResult> {
    return this.showDialog({
      title,
      message,
      type: 'confirm',
      confirmText,
      cancelText,
      showCancel: true,
      icon: 'help_outline'
    });
  }

  /**
   * Show a delete confirmation dialog
   */
  showDelete(
    title: string = 'Delete Confirmation',
    message: string = 'Are you sure you want to delete this item? This action cannot be undone.',
    customData?: any
  ): Observable<MessageBoxResult> {
    return this.showDialog({
      title,
      message,
      type: 'delete',
      confirmText: 'Delete',
      cancelText: 'Cancel',
      showCancel: true,
      icon: 'delete_outline',
      customData
    });
  }

  /**
   * Show a warning dialog
   */
  showWarning(
    title: string,
    message: string,
    confirmText: string = 'OK'
  ): Observable<MessageBoxResult> {
    return this.showDialog({
      title,
      message,
      type: 'warning',
      confirmText,
      showCancel: false,
      icon: 'warning'
    });
  }

  /**
   * Show an alert dialog
   */
  showAlert(
    title: string,
    message: string,
    confirmText: string = 'OK'
  ): Observable<MessageBoxResult> {
    return this.showDialog({
      title,
      message,
      type: 'alert',
      confirmText,
      showCancel: false,
      icon: 'info'
    });
  }

  /**
   * Show a success dialog
   */
  showSuccess(
    title: string,
    message: string,
    confirmText: string = 'OK'
  ): Observable<MessageBoxResult> {
    return this.showDialog({
      title,
      message,
      type: 'success',
      confirmText,
      showCancel: false,
      icon: 'check_circle'
    });
  }

  /**
   * Show a selection dialog with options
   */
  showSelect(
    title: string,
    message: string,
    options: MessageBoxOption[],
    customData?: any
  ): Observable<MessageBoxResult> {
    return this.showDialog({
      title,
      message,
      type: 'select',
      options,
      confirmText: 'Select',
      cancelText: 'Cancel',
      showCancel: true,
      icon: 'list',
      customData
    });
  }

  /**
   * Show an input dialog
   */
  showInput(
    title: string,
    message: string,
    placeholder: string = '',
    defaultValue: string = '',
    customData?: any
  ): Observable<MessageBoxResult> {
    return this.showDialog({
      title,
      message,
      type: 'input',
      confirmText: 'OK',
      cancelText: 'Cancel',
      showCancel: true,
      icon: 'edit',
      customData: { ...customData, placeholder, defaultValue }
    });
  }

  /**
   * Show a custom dialog with full configuration
   */
  showDialog(data: MessageBoxData): Observable<MessageBoxResult> {
    // Prevent multiple dialogs from being created simultaneously
    if (this.isCreatingDialog) {
      return new Observable(observer => {
        observer.next({ confirmed: false });
        observer.complete();
      });
    }

    this.isCreatingDialog = true;
    const resultSubject = new Subject<MessageBoxResult>();

    try {
      // Create the component
      const componentRef = createComponent(MessageBoxComponent, {
        environmentInjector: this.injector.get(EnvironmentInjector)
      });

      // Add to the DOM first
      this.appRef.attachView(componentRef.hostView);
      const domElement = (componentRef.hostView as any).rootNodes[0] as HTMLElement;
      document.body.appendChild(domElement);

      // Set the data after DOM attachment
      componentRef.instance.data = data;

      // Use setTimeout to ensure the data is set and component is initialized
      setTimeout(() => {
        // Trigger change detection to ensure data binding
        componentRef.changeDetectorRef.detectChanges();
      }, 0);

      // Subscribe to the result
      componentRef.instance.result.subscribe((result: MessageBoxResult) => {
        resultSubject.next(result);
        resultSubject.complete();
        this.closeDialog(componentRef);
      });

      componentRef.instance.closed.subscribe(() => {
        resultSubject.next({ confirmed: false });
        resultSubject.complete();
        this.closeDialog(componentRef);
      });

      // Keep track of active dialogs
      this.activeDialogs.push(componentRef);

      // Reset the flag after a short delay
      setTimeout(() => {
        this.isCreatingDialog = false;
      }, 100);

    } catch (error) {
      this.isCreatingDialog = false;
      resultSubject.error(error);
    }

    return resultSubject.asObservable();
  }

  /**
   * Close a specific dialog
   */
  private closeDialog(componentRef: ComponentRef<MessageBoxComponent>): void {
    const index = this.activeDialogs.indexOf(componentRef);
    if (index > -1) {
      this.activeDialogs.splice(index, 1);
    }

    try {
      this.appRef.detachView(componentRef.hostView);
      componentRef.destroy();
    } catch (error) {
      console.error('Error closing dialog:', error);
    }

    // Reset creation flag if no dialogs are active
    if (this.activeDialogs.length === 0) {
      this.isCreatingDialog = false;
    }
  }

  /**
   * Close all dialogs
   */
  closeAllDialogs(): void {
    this.activeDialogs.forEach(dialog => {
      try {
        this.appRef.detachView(dialog.hostView);
        dialog.destroy();
      } catch (error) {
        console.error('Error closing dialog:', error);
      }
    });
    this.activeDialogs = [];
    this.isCreatingDialog = false;
  }
}
