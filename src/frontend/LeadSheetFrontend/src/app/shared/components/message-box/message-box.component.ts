import { CommonModule } from '@angular/common';
import { Component, Input, Output, EventEmitter, OnInit, OnDestroy, OnChanges, SimpleChanges, HostListener, ChangeDetectorRef } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatIconModule } from '@angular/material/icon';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatRadioModule } from '@angular/material/radio';
import { trigger, transition, style, animate, state } from '@angular/animations';
import { MessageBoxData, MessageBoxResult, MessageBoxOption } from '../../models/message-box.models';

@Component({
  selector: 'app-message-box',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    MatIconModule,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatRadioModule
  ],
  templateUrl: './message-box.component.html',
  styleUrls: ['./message-box.component.css'],
  animations: [
    trigger('dialogAnimation', [
      state('void', style({
        opacity: 0,
        transform: 'scale(0.8) translateY(-50px)'
      })),
      state('*', style({
        opacity: 1,
        transform: 'scale(1) translateY(0)'
      })),
      transition('void => *', animate('200ms cubic-bezier(0.25, 0.8, 0.25, 1)')),
      transition('* => void', animate('150ms cubic-bezier(0.25, 0.8, 0.25, 1)'))
    ]),
    trigger('overlayAnimation', [
      state('void', style({ opacity: 0 })),
      state('*', style({ opacity: 1 })),
      transition('void => *', animate('200ms ease-out')),
      transition('* => void', animate('150ms ease-in'))
    ])
  ]
})
export class MessageBoxComponent implements OnInit, OnDestroy, OnChanges {
  @Input() data!: MessageBoxData;
  @Output() result = new EventEmitter<MessageBoxResult>();
  @Output() closed = new EventEmitter<void>();

  selectedOption: any = null;
  inputValue: string = '';
  isVisible: boolean = false;
  isProcessing: boolean = false;
  private isDestroyed: boolean = false;

  constructor(private cdr: ChangeDetectorRef) {}

  // Getter to ensure data is available
  get dialogData(): MessageBoxData {
    return this.data || {
      title: 'Dialog',
      message: '',
      type: 'confirm',
      confirmText: 'OK',
      cancelText: 'Cancel',
      showCancel: true
    };
  }

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['data'] && changes['data'].currentValue) {
      this.setupDialogData();
      this.cdr.detectChanges();
    }
  }

  private setupDialogData(): void {
    // Set default values for input dialog
    if (this.dialogData.type === 'input' && this.dialogData.customData) {
      this.inputValue = this.dialogData.customData.defaultValue || '';
    }

    // Set first option as default for select dialog
    if (this.dialogData.type === 'select' && this.dialogData.options && this.dialogData.options.length > 0) {
      this.selectedOption = this.dialogData.options[0].value;
    }
  }

  ngOnInit(): void {
    // Prevent multiple initialization
    if (this.isDestroyed) return;

    // Ensure data is properly initialized
    if (!this.data) {
      console.error('MessageBoxComponent: No data provided');
      this.data = {
        title: 'Dialog',
        message: '',
        type: 'confirm',
        confirmText: 'OK',
        cancelText: 'Cancel',
        showCancel: true
      };
    }

    // Add a small delay to trigger animation
    setTimeout(() => {
      if (!this.isDestroyed) {
        this.isVisible = true;
      }
    }, 50); // Increased delay slightly

    // Setup dialog data
    this.setupDialogData();

    // Add escape key listener
    document.addEventListener('keydown', this.onEscapeKey);
    // Prevent body scroll
    document.body.style.overflow = 'hidden';
  }

  ngOnDestroy(): void {
    this.isDestroyed = true;
    document.removeEventListener('keydown', this.onEscapeKey);
    document.body.style.overflow = '';
  }

  @HostListener('document:keydown.escape', ['$event'])
  onEscapeKey = (event: KeyboardEvent): void => {
    if (event.key === 'Escape' && !this.isProcessing && !this.isDestroyed) {
      this.onCancel();
    }
  };

  onConfirm(): void {
    if (this.isProcessing || this.isDestroyed) return;
    this.isProcessing = true;

    const result: MessageBoxResult = {
      confirmed: true,
      customData: this.dialogData.customData
    };

    if (this.dialogData.type === 'select') {
      result.selectedOption = this.selectedOption;
    }

    if (this.dialogData.type === 'input') {
      result.inputValue = this.inputValue.trim();
    }

    this.isVisible = false;
    setTimeout(() => {
      if (!this.isDestroyed) {
        this.result.emit(result);
      }
    }, 150);
  }

  onCancel(): void {
    if (this.isProcessing || this.isDestroyed) return;
    this.isProcessing = true;

    this.isVisible = false;
    setTimeout(() => {
      if (!this.isDestroyed) {
        this.closed.emit();
      }
    }, 150);
  }

  onOverlayClick(event: MouseEvent): void {
    if (event.target === event.currentTarget && !this.isProcessing) {
      this.onCancel();
    }
  }

  getIconByType(): string {
    if (this.dialogData.icon) {
      return this.dialogData.icon;
    }

    switch (this.dialogData.type) {
      case 'delete':
        return 'delete_outline';
      case 'warning':
        return 'warning';
      case 'success':
        return 'check_circle';
      case 'info':
      case 'alert':
        return 'info';
      case 'select':
        return 'list';
      case 'input':
        return 'edit';
      default:
        return 'help_outline';
    }
  }

  getIconColorClass(): string {
    switch (this.dialogData.type) {
      case 'delete':
        return 'text-red-500';
      case 'warning':
        return 'text-yellow-500';
      case 'success':
        return 'text-green-500';
      case 'info':
      case 'alert':
        return 'text-blue-500';
      default:
        return 'text-gray-500';
    }
  }

  getConfirmButtonClass(): string {
    switch (this.dialogData.type) {
      case 'delete':
        return 'btn-danger';
      case 'warning':
        return 'btn-warning';
      case 'success':
        return 'btn-success';
      default:
        return 'btn-primary';
    }
  }

  isConfirmDisabled(): boolean {
    if (this.dialogData.type === 'input') {
      return !this.inputValue.trim();
    }
    if (this.dialogData.type === 'select') {
      return this.selectedOption === null || this.selectedOption === undefined;
    }
    return false;
  }

  onOptionSelect(option: MessageBoxOption): void {
    if (!this.isProcessing && !this.isDestroyed) {
      this.selectedOption = option.value;
    }
  }

  isOptionSelected(option: MessageBoxOption): boolean {
    return this.selectedOption === option.value;
  }

  getOptionButtonClass(option: MessageBoxOption): string {
    const baseClass = 'option-button';
    const variantClass = option.variant || 'secondary';
    const selectedClass = this.isOptionSelected(option) ? 'selected' : '';

    return `${baseClass} ${variantClass} ${selectedClass}`;
  }
}
