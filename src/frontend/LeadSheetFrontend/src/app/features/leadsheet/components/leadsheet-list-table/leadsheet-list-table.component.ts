import { CommonModule } from '@angular/common';
import { Component, OnInit, OnDestroy, ViewChild } from '@angular/core';
import { Router } from '@angular/router';
import { ReactiveFormsModule, FormBuilder, FormGroup } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatChipsModule } from '@angular/material/chips';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatMenuModule } from '@angular/material/menu';
import { MatTooltipModule } from '@angular/material/tooltip';
import { MatSnackBarModule } from '@angular/material/snack-bar';
import { MatDialogModule, MatDialog } from '@angular/material/dialog';
import { Subject, takeUntil, debounceTime, distinctUntilChanged } from 'rxjs';

import { CustomTableComponent, TableColumn, TableAction, TableMenuItem } from '../../../../shared/components/custom-table/custom-table.component';
import { CustomSelectComponent, type SelectOption } from '../../../../shared/components/custom-select';

import { LeadsheetService } from '../../../../core/services/leadsheet.service';
import { FileViewerService } from '../../../../core/services/file-viewer.service';
import { NotificationService } from '../../../../core/services/notification.service';
import { MessageBoxService } from '../../../../shared/services/message-box.service';
import { LeadSheetDto } from '../../../../core/models/leadsheet.models';
import { LeadSheetStatus, Genre } from '../../../../core/enums/leadsheet.enums';

interface LeadSheetTableData extends LeadSheetDto {
  selected?: boolean;
}

@Component({
  selector: 'app-leadsheet-list-table',
  standalone: true,
  templateUrl: './leadsheet-list-table.component.html',
  styleUrls: ['./leadsheet-list-table.component.css'],
  imports: [
    CommonModule,
    ReactiveFormsModule,
    CustomTableComponent,
    CustomSelectComponent,
    MatButtonModule,
    MatIconModule,
    MatChipsModule,
    MatProgressSpinnerModule,
    MatMenuModule,
    MatTooltipModule,
    MatSnackBarModule,
    MatDialogModule
  ]
})
export class LeadsheetListTableComponent implements OnInit, OnDestroy {
  @ViewChild(CustomTableComponent) customTable!: CustomTableComponent;

  // Table data and state
  tableData: LeadSheetTableData[] = [];
  filteredData: LeadSheetTableData[] = [];
  selectedRows: LeadSheetTableData[] = [];

  isLoading = false;
  isBulkDeleting = false;
  searchForm: FormGroup;

  // Table configuration
  columns: TableColumn[] = [
    {
      key: 'title',
      label: 'Title',
      sortable: true,
      width: '200px'
    },
    {
      key: 'composerName',
      label: 'Composer',
      sortable: true,
      width: '150px'
    },
    {
      key: 'genreName',
      label: 'Genre',
      sortable: true,
      width: '120px',
      type: 'custom'
    },
    {
      key: 'status',
      label: 'Status',
      sortable: true,
      width: '120px',
      type: 'custom'
    },
    {
      key: 'price',
      label: 'Price',
      sortable: true,
      width: '100px',
      type: 'custom'
    },
    {
      key: 'hasFiles',
      label: 'Files',
      sortable: true,
      width: '80px',
      type: 'custom'
    },
    {
      key: 'createdAt',
      label: 'Created',
      sortable: true,
      width: '120px',
      type: 'date'
    },
    {
      key: 'updatedAt',
      label: 'Updated',
      sortable: true,
      width: '120px',
      type: 'date'
    }
  ];

  actions: TableAction[] = [
    {
      label: 'View Details',
      icon: 'visibility',
      action: (item: LeadSheetTableData) => this.onView(item),
      color: 'primary'
    },
    {
      label: 'View PDF',
      icon: 'picture_as_pdf',
      action: (item: LeadSheetTableData) => this.onViewPdf(item),
      color: 'primary',
      visible: (item: LeadSheetTableData) => this.canViewPdf(item),
      disabled: (item: LeadSheetTableData) => this.isViewingPdf(item.mainFileId)
    },
    {
      label: 'Download PDF',
      icon: 'download',
      action: (item: LeadSheetTableData) => this.onDownloadPdf(item),
      color: 'accent',
      visible: (item: LeadSheetTableData) => this.canViewPdf(item)
    }
  ];

  menuActions: TableMenuItem[] = [
    {
      label: 'Edit',
      icon: 'edit',
      action: (item: LeadSheetTableData) => this.onEdit(item)
    },
    {
      label: 'Duplicate',
      icon: 'content_copy',
      action: (item: LeadSheetTableData) => this.onDuplicate(item)
    },
    {
      label: 'Publish',
      icon: 'public',
      action: (item: LeadSheetTableData) => this.onPublishFromTable(item),
      visible: (item: LeadSheetTableData) => this.canPublish(item)
    },
    {
      divider: true,
      label: '',
      icon: '',
      action: () => {}
    },
    {
      label: 'Export',
      icon: 'download',
      action: (item: LeadSheetTableData) => this.onExportSingle(item)
    },
    {
      divider: true,
      label: '',
      icon: '',
      action: () => {}
    },
    {
      label: 'Delete',
      icon: 'delete',
      action: (item: LeadSheetTableData) => this.onDelete(item),
      class: 'text-red-600 hover:bg-red-50'
    }
  ];

  // PDF viewing state
  viewingFileIds = new Set<string>();

  // Filter options
  statusOptions: SelectOption[] = [
    { value: 'all', label: 'All Status' },
    { value: LeadSheetStatus.Draft, label: 'Draft' },
    { value: LeadSheetStatus.Ready, label: 'Ready' },
    { value: LeadSheetStatus.Published, label: 'Published' }
  ];

  genreOptions: SelectOption[] = [
    { value: 'all', label: 'All Genres' },
    { value: Genre.Jazz, label: 'Jazz' },
    { value: Genre.Blues, label: 'Blues' },
    { value: Genre.Rock, label: 'Rock' },
    { value: Genre.Pop, label: 'Pop' },
    { value: Genre.Classical, label: 'Classical' },
    { value: Genre.Folk, label: 'Folk' },
    { value: Genre.Country, label: 'Country' },
    { value: Genre.Latin, label: 'Latin' },
    { value: Genre.Other, label: 'Other' }
  ];

  fileStatusOptions: SelectOption[] = [
    { value: 'all', label: 'All Files' },
    { value: 'hasFiles', label: 'Has Files' },
    { value: 'noFiles', label: 'No Files' },
    { value: 'hasPdf', label: 'Has PDF' },
    { value: 'noPdf', label: 'No PDF' }
  ];

  sortOptions = [
    { value: 'title', label: 'Title' },
    { value: 'composer', label: 'Composer' },
    { value: 'status', label: 'Status' },
    { value: 'genre', label: 'Genre' },
    { value: 'createdAt', label: 'Created Date' },
    { value: 'updatedAt', label: 'Updated Date' },
    { value: 'price', label: 'Price' }
  ];

  // Enums for template
  LeadSheetStatus = LeadSheetStatus;
  Genre = Genre;

  private destroy$ = new Subject<void>();
  private originalData: LeadSheetDto[] = [];

  constructor(
    private router: Router,
    private fb: FormBuilder,
    private leadsheetService: LeadsheetService,
    private fileViewerService: FileViewerService,
    private notificationService: NotificationService,
    private messageBoxService: MessageBoxService,
    private dialog: MatDialog
  ) {
    this.searchForm = this.fb.group({
      search: [''],
      status: ['all'],
      genre: ['all'],
      hasFiles: ['all'],
      sortBy: ['title'],
      sortDirection: ['asc']
    });
  }

  ngOnInit(): void {
    this.loadLeadsheets();
    this.setupSearch();
  }

  private loadLeadsheets(): void {
    this.isLoading = true;

    this.leadsheetService.getMyLeadsheets()
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (leadsheets) => {
          this.originalData = leadsheets.map(ls => ({
            ...ls,
            tags: ls.tags || []
          }));
          this.tableData = [...this.originalData];
          this.applyFilters();
          this.isLoading = false;
        },
        error: (error) => {
          console.error('Error loading leadsheets:', error);
          this.notificationService.error('Failed to load leadsheets. Please try again.');
          this.isLoading = false;
        }
      });
  }

  private setupSearch(): void {
    this.searchForm.valueChanges
      .pipe(
        takeUntil(this.destroy$),
        debounceTime(300),
        distinctUntilChanged()
      )
      .subscribe(() => {
        this.applyFilters();
      });
  }

  private applyFilters(): void {
    const formValue = this.searchForm.value;

    let filtered = [...this.originalData];

    // Apply search filter
    if (formValue.search) {
      const searchTerm = formValue.search.toLowerCase();
      filtered = filtered.filter(item =>
        item.title.toLowerCase().includes(searchTerm) ||
        (item.composerName?.toLowerCase().includes(searchTerm) || item.composer?.toLowerCase().includes(searchTerm)) ||
        (item.description?.toLowerCase().includes(searchTerm) || false) ||
        item.tags.some((tag: string) => tag.toLowerCase().includes(searchTerm))
      );
    }

    // Apply status filter
    if (formValue.status && formValue.status !== 'all') {
      filtered = filtered.filter(item => item.status === formValue.status);
    }

    // Apply genre filter
    if (formValue.genre && formValue.genre !== 'all') {
      filtered = filtered.filter(item => item.genreName === formValue.genre);
    }

    // Apply file status filter
    if (formValue.hasFiles && formValue.hasFiles !== 'all') {
      switch (formValue.hasFiles) {
        case 'hasFiles':
          filtered = filtered.filter(item => Boolean(item.hasConfirmedFiles));
          break;
        case 'noFiles':
          filtered = filtered.filter(item => !item.hasConfirmedFiles);
          break;
        case 'hasPdf':
          filtered = filtered.filter(item => Boolean(item.hasConfirmedFiles && item.mainFileId));
          break;
        case 'noPdf':
          filtered = filtered.filter(item => Boolean(!item.hasConfirmedFiles || !item.mainFileId));
          break;
      }
    }

    this.filteredData = filtered;
  }

  // Table event handlers
  onSelectionChange(selectedRows: LeadSheetTableData[]): void {
    this.selectedRows = selectedRows;
  }

  onView(item: LeadSheetTableData): void {
    this.router.navigate(['/leadsheets', item.id]);
  }

  onEdit(item: LeadSheetTableData): void {
    this.router.navigate(['/leadsheets/edit', item.id]);
  }

  onDelete(item: LeadSheetTableData): void {
    this.deleteLeadsheet(item);
  }

  onDuplicate(item: LeadSheetTableData): void {
    this.duplicateLeadsheet(item);
  }

  onPublishFromTable(item: LeadSheetTableData): void {
    this.onPublish(item);
  }

  onExportSingle(item: LeadSheetTableData): void {
    const csvData = this.convertToCSV([item]);
    this.downloadCSV(csvData, `leadsheet-${item.title.replace(/[^a-z0-9]/gi, '_').toLowerCase()}.csv`);
  }

  // Selection methods
  isAllSelected(): boolean {
    return this.selectedRows.length === this.filteredData.length && this.filteredData.length > 0;
  }

  masterToggle(): void {
    // This will be handled by the custom table component itself
    // For now, we'll update the selected rows based on current state
    if (this.isAllSelected()) {
      this.selectedRows = [];
    } else {
      this.selectedRows = [...this.filteredData];
    }
  }

  getSelectedCount(): number {
    return this.selectedRows.length;
  }

  // Bulk actions
  bulkDelete(): void {
    const selectedLeadsheets = this.selectedRows;
    if (selectedLeadsheets.length === 0 || this.isLoading || this.isBulkDeleting) return;

    // Set flag to prevent multiple calls
    this.isBulkDeleting = true;

    const count = selectedLeadsheets.length;
    const message = `Are you sure you want to delete <strong>${count} lead sheet(s)</strong>? This action cannot be undone.`;

    this.messageBoxService.showDelete(
      'Bulk Delete Lead Sheets',
      message
    ).subscribe(result => {
      this.isBulkDeleting = false; // Reset flag after dialog closes

      if (result.confirmed) {
        this.isLoading = true;

        // Create array of delete promises
        const deletePromises = selectedLeadsheets.map((leadsheet: LeadSheetTableData) =>
          this.leadsheetService.deleteLeadsheet(leadsheet.id).toPromise()
        );

        Promise.all(deletePromises)
          .then(() => {
            this.notificationService.success(
              `${selectedLeadsheets.length} lead sheet(s) deleted successfully`,
              'Bulk Delete Successful'
            );
            this.selectedRows = [];
            this.loadLeadsheets();
          })
          .catch((error) => {
            console.error('Error deleting leadsheets:', error);
            this.notificationService.error(
              'Failed to delete some lead sheets. Please try again.',
              'Bulk Delete Failed'
            );
            this.isLoading = false;
          });
      }
    });
  }

  bulkPublish(): void {
    const selectedLeadsheets = this.selectedRows.filter((ls: LeadSheetTableData) => ls.status === LeadSheetStatus.Ready);
    if (selectedLeadsheets.length === 0) {
      this.notificationService.warning('No ready leadsheets selected for publishing');
      return;
    }

    this.isLoading = true;

    const publishPromises = selectedLeadsheets.map((leadsheet: LeadSheetTableData) =>
      this.leadsheetService.publishLeadsheet(leadsheet.id).toPromise()
    );

    Promise.all(publishPromises)
      .then(() => {
        this.notificationService.success(
          `${selectedLeadsheets.length} leadsheet(s) published successfully`,
          'Bulk Publish Successful'
        );
        this.selectedRows = [];
        this.loadLeadsheets();
      })
      .catch((error) => {
        console.error('Error publishing leadsheets:', error);
        this.notificationService.error(
          'Failed to publish some leadsheets. Please try again.',
          'Bulk Publish Failed'
        );
        this.isLoading = false;
      });
  }



  async onDownloadPdf(leadsheet: LeadSheetDto): Promise<void> {
    if (!leadsheet.mainFileId) {
      this.notificationService.warning('No PDF file available for download');
      return;
    }

    try {
      await this.fileViewerService.downloadLeadsheet({
        id: leadsheet.id,
        mainFileId: leadsheet.mainFileId,
        title: leadsheet.title,
        composer: leadsheet.composerName || 'Unknown'
      });
      this.notificationService.info('Download started');
    } catch (error) {
      console.error('Error downloading PDF:', error);
      this.notificationService.error(
        error instanceof Error ? error.message : 'Failed to download PDF. Please try again.',
        'Download Error'
      );
    }
  }

  isViewingPdf(fileId?: string): boolean {
    return fileId ? this.viewingFileIds.has(fileId) : false;
  }

  // Status and File methods
  getStatusClass(status: LeadSheetStatus): string {
    switch (status) {
      case LeadSheetStatus.Draft: return 'status-draft';
      case LeadSheetStatus.Ready: return 'status-ready';
      case LeadSheetStatus.Published: return 'status-published';
      default: return '';
    }
  }

  getStatusIcon(status: LeadSheetStatus): string {
    switch (status) {
      case LeadSheetStatus.Draft: return 'edit';
      case LeadSheetStatus.Ready: return 'check_circle';
      case LeadSheetStatus.Published: return 'public';
      default: return 'help';
    }
  }

  getFileStatusIcon(leadsheet: LeadSheetDto): string {
    if (leadsheet.hasConfirmedFiles && leadsheet.mainFileId) {
      return 'picture_as_pdf';
    } else if (leadsheet.hasConfirmedFiles) {
      return 'attach_file';
    } else {
      return 'hourglass_empty';
    }
  }

  getFileStatusColor(leadsheet: LeadSheetDto): 'primary' | 'accent' | 'warn' | '' {
    if (leadsheet.hasConfirmedFiles && leadsheet.mainFileId) {
      return 'primary';
    } else if (leadsheet.hasConfirmedFiles) {
      return 'accent';
    } else {
      return 'warn';
    }
  }

  canViewPdf(leadsheet: LeadSheetDto): boolean {
    return leadsheet.hasConfirmedFiles && !!leadsheet.mainFileId;
  }

  canPublish(leadsheet: LeadSheetDto): boolean {
    return leadsheet.status === LeadSheetStatus.Ready;
  }

  duplicateLeadsheet(leadsheet: LeadSheetTableData): void {
    // For now, just show a success message and reload.
    // The actual duplicate API would need to be implemented in the service
    this.notificationService.success(`Duplicate feature for "${leadsheet.title}" coming soon!`);

    // TODO: Implement actual duplication when API is available
    // this.leadsheetService.duplicateLeadsheet(leadsheet.id)
    //   .pipe(takeUntil(this.destroy$))
    //   .subscribe({
    //     next: (duplicated: any) => {
    //       this.notificationService.success(`Successfully duplicated "${leadsheet.title}"`);
    //       this.loadLeadsheets();
    //       this.router.navigate(['/leadsheets', duplicated.id, 'edit']);
    //     },
    //     error: (error: any) => {
    //       console.error('Error duplicating leadsheet:', error);
    //       this.notificationService.error('Failed to duplicate lead sheet. Please try again.');
    //     }
    //   });
  }

  deleteLeadsheet(leadsheet: LeadSheetTableData): void {
    const message = `Are you sure you want to delete "<strong>${leadsheet.title}</strong>"? This action cannot be undone.`;

    this.messageBoxService.showDelete(
      'Delete Lead Sheet',
      message
    ).subscribe(result => {
      if (result.confirmed) {
        this.leadsheetService.deleteLeadsheet(leadsheet.id)
          .pipe(takeUntil(this.destroy$))
          .subscribe({
            next: () => {
              this.notificationService.success(`Successfully deleted "${leadsheet.title}"`);
              this.loadLeadsheets();
            },
            error: (error) => {
              console.error('Error deleting leadsheet:', error);
              this.notificationService.error('Failed to delete lead sheet. Please try again.');
            }
          });
      }
    });
  }

  exportSelected(): void {
    const selectedData = this.selectedRows;
    if (selectedData.length === 0) {
      this.notificationService.warning('No leadsheets selected for export');
      return;
    }

    // Simple CSV export
    const csvData = this.convertToCSV(selectedData);
    this.downloadCSV(csvData, 'leadsheets-export.csv');
  }

  clearFilters(): void {
    this.searchForm.reset({
      search: '',
      status: 'all',
      genre: 'all',
      hasFiles: 'all',
      sortBy: 'title',
      sortDirection: 'asc'
    });
  }

  hasActiveFilters(): boolean {
    const formValue = this.searchForm.value;
    return !!(
      formValue.search?.trim() ||
      (formValue.status && formValue.status !== 'all') ||
      (formValue.genre && formValue.genre !== 'all') ||
      (formValue.hasFiles && formValue.hasFiles !== 'all')
    );
  }

  // Navigation methods
  onCreateNew(): void {
    this.router.navigate(['/leadsheets/create']);
  }

  onViewDetail(leadsheet: LeadSheetDto): void {
    this.router.navigate(['/leadsheets', leadsheet.id]);
  }

  onPublish(leadsheet: LeadSheetDto): void {
    console.log('🎯 Starting publish for leadsheet:', leadsheet.id);
    console.log('🎯 Leadsheet object:', leadsheet);

    this.leadsheetService.publishLeadsheet(leadsheet.id)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (result) => {
          console.log('✅ Publish completed successfully:', result);
          this.notificationService.success('Leadsheet published successfully');
          this.loadLeadsheets();
        },
        error: (error) => {
          console.error('❌ Error publishing leadsheet:', error);
          console.error('❌ Error details - Status:', error.status);
          console.error('❌ Error details - Message:', error.message);
          console.error('❌ Error details - URL:', error.url);
          this.notificationService.error('Failed to publish leadsheet');
        }
      });
  }

  // Utility methods
  formatDate(date: string | Date | undefined): string {
    if (!date) return 'N/A';
    return new Date(date).toLocaleDateString();
  }

  formatPrice(price: number | undefined): string {
    if (!price) return 'Free';
    return `$${price.toFixed(2)}`;
  }

  // PDF viewing methods
  async onViewPdf(leadsheet: LeadSheetTableData): Promise<void> {
    if (!leadsheet.mainFileId) {
      this.notificationService.warning('No PDF file available for this leadsheet');
      return;
    }

    try {
      this.viewingFileIds.add(leadsheet.mainFileId);

      // Use the FileViewerService to view/open the PDF
      const fileName = `${leadsheet.title}_${leadsheet.composerName || 'Unknown'}.pdf`;
      const viewerWindow = await this.fileViewerService.viewPdf(
        leadsheet.mainFileId,
        fileName,
        { fallbackToDownload: true }
      );

      if (viewerWindow) {
        this.notificationService.info(`Opening PDF for "${leadsheet.title}"`);
      } else {
        this.notificationService.warning('PDF viewer may have been blocked by popup blocker');
      }
    } catch (error) {
      console.error('Error viewing PDF:', error);
      this.notificationService.error(
        error instanceof Error ? error.message : 'Failed to open PDF. Please try again.',
        'PDF Viewer Error'
      );
    } finally {
      this.viewingFileIds.delete(leadsheet.mainFileId);
    }
  }

  private convertToCSV(data: LeadSheetDto[]): string {
    const headers = ['Title', 'Composer', 'Genre', 'Status', 'Price', 'Has Files', 'Created At'];
    const csvArray = [headers.join(',')];

    data.forEach(item => {
      const row = [
        `"${item.title}"`,
        `"${item.composerName || item.composer}"`,
        `"${item.genreName}"`,
        `"${item.status}"`,
        `"${this.formatPrice(item.price)}"`,
        `"${item.hasConfirmedFiles ? 'Yes' : 'No'}"`,
        `"${this.formatDate(item.createdAt)}"`
      ];
      csvArray.push(row.join(','));
    });

    return csvArray.join('\n');
  }

  private downloadCSV(csvData: string, filename: string): void {
    const blob = new Blob([csvData], { type: 'text/csv' });
    const url = window.URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = filename;
    link.click();
    window.URL.revokeObjectURL(url);
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }
}
