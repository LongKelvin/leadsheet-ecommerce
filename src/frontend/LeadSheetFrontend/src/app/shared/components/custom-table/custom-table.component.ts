import { CommonModule } from '@angular/common';
import { Component, Input, Output, EventEmitter, OnInit, OnChanges, SimpleChanges, HostListener, ElementRef, ViewChild, AfterViewInit } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { MatButtonModule } from '@angular/material/button';
import { MatTooltipModule } from '@angular/material/tooltip';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatChipsModule } from '@angular/material/chips';

export interface TableColumn {
  key: string;
  label: string;
  sortable?: boolean;
  width?: string;
  type?: 'text' | 'date' | 'price' | 'status' | 'actions' | 'checkbox' | 'custom';
  customTemplate?: string; // For custom content
}

export interface TableAction {
  icon: string;
  label: string;
  color?: 'primary' | 'accent' | 'warn';
  disabled?: (item: any) => boolean;
  visible?: (item: any) => boolean;
  action: (item: any) => void;
}

export interface TableMenuItem {
  icon: string;
  label: string;
  disabled?: (item: any) => boolean;
  visible?: (item: any) => boolean;
  action: (item: any) => void;
  divider?: boolean;
  class?: string;
}

@Component({
  selector: 'app-custom-table',
  standalone: true,
  imports: [
    CommonModule,
    MatIconModule,
    MatButtonModule,
    MatTooltipModule,
    MatCheckboxModule,
    MatChipsModule
  ],
  templateUrl: './custom-table.component.html',
  styleUrls: ['./custom-table.component.css']
})
export class CustomTableComponent implements OnInit, OnChanges, AfterViewInit {
  @Input() data: any[] = [];
  @Input() columns: TableColumn[] = [];
  @Input() actions: TableAction[] = [];
  @Input() menuActions: TableMenuItem[] = [];
  @Input() selectable = false;
  @Input() isLoading = false;
  @Input() selectedItems: any[] = [];
  @Input() sortColumn = '';
  @Input() sortDirection: 'asc' | 'desc' = 'asc';
  @Input() noDataMessage = 'No data available';
  @Input() noDataSubtitle = 'Try adjusting your search criteria or filters';

  @Output() selectionChange = new EventEmitter<any[]>();
  @Output() sortChange = new EventEmitter<{ column: string; direction: 'asc' | 'desc' }>();
  @Output() actionClick = new EventEmitter<{ action: string; item: any }>();

  allSelected = false;
  indeterminate = false;
  openDropdownItem: any = null; // Track which dropdown is open
  activeDropdownElement: HTMLElement | null = null; // Track the dropdown element

  @HostListener('document:click', ['$event'])
  onDocumentClick(event: Event) {
    this.openDropdownItem = null;
    this.activeDropdownElement = null;
  }

  @HostListener('window:resize', ['$event'])
  onWindowResize() {
    if (this.openDropdownItem && this.activeDropdownElement) {
      this.positionDropdown(this.activeDropdownElement);
    }
  }

  @HostListener('window:scroll', ['$event'])
  onWindowScroll() {
    if (this.openDropdownItem && this.activeDropdownElement) {
      this.positionDropdown(this.activeDropdownElement);
    }
  }

  ngOnInit() {
    this.updateSelectionState();
  }

  ngAfterViewInit() {
    // Component is ready for view operations
  }

  ngOnChanges(changes: SimpleChanges) {
    if (changes['selectedItems'] || changes['data']) {
      this.updateSelectionState();
    }
  }

  updateSelectionState() {
    const selectedCount = this.selectedItems.length;
    const totalCount = this.data.length;

    this.allSelected = selectedCount > 0 && selectedCount === totalCount;
    this.indeterminate = selectedCount > 0 && selectedCount < totalCount;
  }

  toggleAllSelection() {
    if (this.allSelected) {
      this.selectedItems = [];
    } else {
      this.selectedItems = [...this.data];
    }
    this.selectionChange.emit(this.selectedItems);
    this.updateSelectionState();
  }

  toggleItemSelection(item: any) {
    const index = this.selectedItems.findIndex(selected => this.isSameItem(selected, item));

    if (index > -1) {
      this.selectedItems.splice(index, 1);
    } else {
      this.selectedItems.push(item);
    }

    this.selectionChange.emit(this.selectedItems);
    this.updateSelectionState();
  }

  isSelected(item: any): boolean {
    return this.selectedItems.some(selected => this.isSameItem(selected, item));
  }

  private isSameItem(item1: any, item2: any): boolean {
    // Assume items have an 'id' property for comparison
    return item1.id === item2.id;
  }

  onSort(column: TableColumn) {
    if (!column.sortable) return;

    let direction: 'asc' | 'desc' = 'asc';

    if (this.sortColumn === column.key) {
      direction = this.sortDirection === 'asc' ? 'desc' : 'asc';
    }

    this.sortColumn = column.key;
    this.sortDirection = direction;
    this.sortChange.emit({ column: column.key, direction });
  }

  getSortIcon(column: TableColumn): string {
    if (!column.sortable || this.sortColumn !== column.key) {
      return 'unfold_more';
    }
    return this.sortDirection === 'asc' ? 'keyboard_arrow_up' : 'keyboard_arrow_down';
  }

  onActionClick(action: TableAction, item: any) {
    if (action.disabled && action.disabled(item)) return;
    action.action(item);
    this.actionClick.emit({ action: action.label, item });
  }

  onMenuActionClick(menuAction: TableMenuItem, item: any) {
    if (menuAction.disabled && menuAction.disabled(item)) return;
    this.openDropdownItem = null; // Close dropdown after action
    menuAction.action(item);
    this.actionClick.emit({ action: menuAction.label, item });
  }

  toggleActionsMenu(item: any, event?: Event) {
    if (event) {
      event.stopPropagation();
    }

    if (this.openDropdownItem === item) {
      this.openDropdownItem = null;
      this.activeDropdownElement = null;
    } else {
      this.openDropdownItem = item;

      // Position dropdown after it's rendered
      setTimeout(() => {
        const triggerElement = event?.target as HTMLElement;
        if (triggerElement) {
          const dropdown = document.querySelector('.actions-dropdown') as HTMLElement;
          if (dropdown) {
            this.activeDropdownElement = dropdown;
            this.positionDropdown(dropdown, triggerElement);
          }
        }
      }, 0);
    }
  }

  isActionsMenuOpen(item: any): boolean {
    return this.openDropdownItem === item;
  }

  private positionDropdown(dropdown: HTMLElement, triggerElement?: HTMLElement) {
    if (!dropdown) return;

    // Find the trigger element if not provided
    if (!triggerElement) {
      const triggers = document.querySelectorAll('.action-menu');
      for (let i = 0; i < triggers.length; i++) {
        const trigger = triggers[i] as HTMLElement;
        const rect = trigger.getBoundingClientRect();
        if (rect.width > 0 && rect.height > 0) {
          triggerElement = trigger;
          break;
        }
      }
    }

    if (!triggerElement) return;

    const triggerRect = triggerElement.getBoundingClientRect();
    const dropdownRect = dropdown.getBoundingClientRect();
    const viewportWidth = window.innerWidth;
    const viewportHeight = window.innerHeight;

    // Calculate horizontal position
    let left = triggerRect.right - dropdownRect.width;

    // Ensure dropdown doesn't go off the left edge
    if (left < 10) {
      left = triggerRect.left;
    }

    // Ensure dropdown doesn't go off the right edge
    if (left + dropdownRect.width > viewportWidth - 10) {
      left = viewportWidth - dropdownRect.width - 10;
    }

    // Calculate vertical position
    let top = triggerRect.bottom + 8;

    // If dropdown would go below viewport, position it above the trigger
    if (top + dropdownRect.height > viewportHeight - 10) {
      top = triggerRect.top - dropdownRect.height - 8;
    }

    // Ensure dropdown doesn't go above viewport
    if (top < 10) {
      top = 10;
    }

    // Apply positioning
    dropdown.style.left = `${left}px`;
    dropdown.style.top = `${top}px`;
  }

  formatCellValue(value: any, column: TableColumn): string {
    if (value === null || value === undefined) return '';

    switch (column.type) {
      case 'date':
        return new Date(value).toLocaleDateString();
      case 'price':
        return new Intl.NumberFormat('en-US', {
          style: 'currency',
          currency: 'USD'
        }).format(value);
      default:
        return String(value);
    }
  }

  getStatusClass(status: string): string {
    const statusLower = status.toLowerCase();
    switch (statusLower) {
      case 'published':
        return 'status-published';
      case 'ready':
        return 'status-ready';
      case 'draft':
        return 'status-draft';
      default:
        return 'status-default';
    }
  }

  getStatusIcon(status: string): string {
    const statusLower = status.toLowerCase();
    switch (statusLower) {
      case 'published':
        return 'public';
      case 'ready':
        return 'check_circle';
      case 'draft':
        return 'edit';
      default:
        return 'radio_button_unchecked';
    }
  }

  getTotalColumns(): number {
    let count = this.columns.length;
    if (this.selectable) count++;
    if (this.actions.length > 0 || this.menuActions.length > 0) count++;
    return count;
  }

  trackByFn(index: number, item: any): any {
    return item.id || index;
  }
}
