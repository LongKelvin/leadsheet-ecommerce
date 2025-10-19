import { Component, Input, Output, EventEmitter, forwardRef, OnInit, HostListener, ElementRef, ViewChild } from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import { CommonModule } from '@angular/common';

export interface SelectOption {
  value: any;
  label: string;
  disabled?: boolean;
}

@Component({
  selector: 'app-custom-select',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './custom-select.component.html',
  styleUrls: ['./custom-select.component.css'],
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => CustomSelectComponent),
      multi: true
    }
  ]
})
export class CustomSelectComponent implements ControlValueAccessor, OnInit {
  @Input() options: SelectOption[] = [];
  @Input() placeholder: string = 'Select an option';
  @Input() disabled: boolean = false;
  @Input() size: 'sm' | 'md' | 'lg' = 'md';
  @Input() label: string = '';
  @Input() required: boolean = false;
  @Input() error: string = '';
  @Input() id: string = '';

  @Output() selectionChange = new EventEmitter<any>();

  @ViewChild('dropdownContainer', { static: false }) dropdownContainer!: ElementRef;

  isOpen = false;
  selectedValue: any = null;
  selectedOption: SelectOption | null = null;
  focusedIndex = -1;

  // ControlValueAccessor implementation
  private onChange = (value: any) => {};
  private onTouched = () => {};

  constructor(private elementRef: ElementRef) {}

  ngOnInit() {
    // Initialize with first option if no value is set and we have options
    if (this.selectedValue === null && this.options.length > 0) {
      const firstEnabledOption = this.options.find(opt => !opt.disabled);
      if (firstEnabledOption) {
        this.selectOption(firstEnabledOption);
      }
    }
  }

  // ControlValueAccessor methods
  writeValue(value: any): void {
    this.selectedValue = value;
    this.selectedOption = this.options.find(option => option.value === value) || null;
  }

  registerOnChange(fn: (value: any) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  setDisabledState(isDisabled: boolean): void {
    this.disabled = isDisabled;
  }

  toggleDropdown(event?: Event): void {
    if (event) {
      event.stopPropagation();
    }

    if (this.disabled) return;

    this.isOpen = !this.isOpen;
    this.onTouched();

    if (this.isOpen) {
      this.focusedIndex = this.selectedOption ?
        this.options.findIndex(opt => opt.value === this.selectedOption?.value) : 0;

      // Focus the dropdown container for keyboard navigation
      setTimeout(() => {
        if (this.dropdownContainer) {
          this.dropdownContainer.nativeElement.focus();
        }
      }, 0);
    }
  }

  selectOption(option: SelectOption, event?: Event): void {
    if (event) {
      event.stopPropagation();
    }

    if (option.disabled) return;

    this.selectedValue = option.value;
    this.selectedOption = option;
    this.isOpen = false;
    this.focusedIndex = -1;

    this.onChange(option.value);
    this.selectionChange.emit(option.value);
  }

  onKeyDown(event: KeyboardEvent): void {
    switch (event.key) {
      case 'Enter':
      case ' ':
        event.preventDefault();
        if (!this.isOpen) {
          this.toggleDropdown();
        } else if (this.focusedIndex >= 0) {
          this.selectOption(this.options[this.focusedIndex]);
        }
        break;

      case 'Escape':
        event.preventDefault();
        this.isOpen = false;
        this.focusedIndex = -1;
        break;

      case 'ArrowDown':
        event.preventDefault();
        if (!this.isOpen) {
          this.toggleDropdown();
        } else {
          this.navigateOptions(1);
        }
        break;

      case 'ArrowUp':
        event.preventDefault();
        if (this.isOpen) {
          this.navigateOptions(-1);
        }
        break;

      case 'Tab':
        if (this.isOpen) {
          this.isOpen = false;
          this.focusedIndex = -1;
        }
        break;
    }
  }

  private navigateOptions(direction: number): void {
    const enabledOptions = this.options.filter(opt => !opt.disabled);
    if (enabledOptions.length === 0) return;

    let newIndex = this.focusedIndex + direction;

    // Wrap around
    if (newIndex >= this.options.length) {
      newIndex = 0;
    } else if (newIndex < 0) {
      newIndex = this.options.length - 1;
    }

    // Skip disabled options
    while (this.options[newIndex]?.disabled) {
      newIndex += direction;
      if (newIndex >= this.options.length) {
        newIndex = 0;
      } else if (newIndex < 0) {
        newIndex = this.options.length - 1;
      }
    }

    this.focusedIndex = newIndex;
  }

  @HostListener('document:click', ['$event'])
  onDocumentClick(event: Event): void {
    if (!this.elementRef.nativeElement.contains(event.target as Node)) {
      this.isOpen = false;
      this.focusedIndex = -1;
    }
  }

  getDisplayValue(): string {
    return this.selectedOption?.label || this.placeholder;
  }

  isOptionSelected(option: SelectOption): boolean {
    return this.selectedOption?.value === option.value;
  }

  isOptionFocused(index: number): boolean {
    return this.focusedIndex === index;
  }
}
