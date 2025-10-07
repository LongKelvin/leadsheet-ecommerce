import { CommonModule } from '@angular/common';
import { Component, Input, Output, EventEmitter, OnInit, OnChanges, SimpleChanges } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { MatButtonModule } from '@angular/material/button';
import { MatMenuModule } from '@angular/material/menu';
import { MatTooltipModule } from '@angular/material/tooltip';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatChipsModule } from '@angular/material/chips';
import { MatDividerModule } from '@angular/material/divider';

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
    MatMenuModule,
    MatTooltipModule,
    MatCheckboxModule,
    MatChipsModule,
    MatDividerModule
  ],
  templateUrl: './custom-table.component.html',
  styleUrls: ['./custom-table.component.css']
})
export class CustomTableComponent implements OnInit, OnChanges {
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

  ngOnInit() {
    this.updateSelectionState();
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
    menuAction.action(item);
    this.actionClick.emit({ action: menuAction.label, item });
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
