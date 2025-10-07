import { CommonModule } from '@angular/common';
import { Component, Input, Output, EventEmitter, OnInit, OnDestroy } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { MatButtonModule } from '@angular/material/button';
import { trigger, transition, style, animate, state } from '@angular/animations';
import { ToastData } from '../../models/message-box.models';

@Component({
  selector: 'app-toast',
  standalone: true,
  imports: [
    CommonModule,
    MatIconModule,
    MatButtonModule
  ],
  templateUrl: './toast.component.html',
  styleUrls: ['./toast.component.css'],
  animations: [
    trigger('slideInOut', [
      state('void', style({
        transform: 'translateX(100%)',
        opacity: 0
      })),
      state('*', style({
        transform: 'translateX(0)',
        opacity: 1
      })),
      transition('void => *', animate('300ms cubic-bezier(0.25, 0.8, 0.25, 1)')),
      transition('* => void', animate('200ms cubic-bezier(0.25, 0.8, 0.25, 1)'))
    ])
  ]
})
export class ToastComponent implements OnInit, OnDestroy {
  @Input() data!: ToastData;
  @Output() closed = new EventEmitter<void>();

  isVisible: boolean = false;
  progressWidth: number = 100;
  progressInterval?: any;

  ngOnInit(): void {
    // Trigger animation
    setTimeout(() => {
      this.isVisible = true;
    }, 10);

    // Start progress bar if duration is set
    if (this.data.duration && this.data.duration > 0) {
      this.startProgressBar();
    }
  }

  ngOnDestroy(): void {
    if (this.progressInterval) {
      clearInterval(this.progressInterval);
    }
  }

  close(): void {
    this.isVisible = false;
    setTimeout(() => {
      this.closed.emit();
    }, 200);
  }

  onActionClick(): void {
    if (this.data.action) {
      this.data.action.action();
      this.close();
    }
  }

  getIconByType(): string {
    if (this.data.icon) {
      return this.data.icon;
    }

    switch (this.data.type) {
      case 'success':
        return 'check_circle';
      case 'error':
        return 'error';
      case 'warning':
        return 'warning';
      case 'info':
        return 'info';
      default:
        return 'notifications';
    }
  }

  getToastClass(): string {
    return `toast toast-${this.data.type}`;
  }

  private startProgressBar(): void {
    const duration = this.data.duration || 5000;
    const interval = 50; // Update every 50ms
    const decrement = (100 / duration) * interval;

    this.progressInterval = setInterval(() => {
      this.progressWidth -= decrement;
      if (this.progressWidth <= 0) {
        this.progressWidth = 0;
        clearInterval(this.progressInterval);
        this.close();
      }
    }, interval);
  }
}
