import { CommonModule } from '@angular/common';
import { Component, OnInit, OnDestroy, ViewChild } from '@angular/core';
import { Router } from '@angular/router';
import { ReactiveFormsModule, FormBuilder, FormGroup } from '@angular/forms';
import { MatTableModule, MatTableDataSource } from '@angular/material/table';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatChipsModule } from '@angular/material/chips';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatMenuModule } from '@angular/material/menu';
import { MatTooltipModule } from '@angular/material/tooltip';
import { MatSnackBarModule } from '@angular/material/snack-bar';
import { MatCardModule } from '@angular/material/card';
import { MatBadgeModule } from '@angular/material/badge';
import { MatPaginatorModule, MatPaginator } from '@angular/material/paginator';
import { MatSortModule, MatSort } from '@angular/material/sort';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatDialogModule, MatDialog } from '@angular/material/dialog';
import { MatToolbarModule } from '@angular/material/toolbar';
import { MatDividerModule } from '@angular/material/divider';
import { SelectionModel } from '@angular/cdk/collections';
import { Subject, takeUntil, debounceTime, distinctUntilChanged } from 'rxjs';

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
    MatTableModule,
    MatButtonModule,
    MatIconModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatChipsModule,
    MatProgressSpinnerModule,
    MatMenuModule,
    MatTooltipModule,
    MatSnackBarModule,
    MatCardModule,
    MatBadgeModule,
    MatPaginatorModule,
    MatSortModule,
    MatCheckboxModule,
    MatDialogModule,
    MatToolbarModule,
    MatDividerModule
  ]
})
export class LeadsheetListTableComponent implements OnInit, OnDestroy {
  @ViewChild(MatPaginator) paginator!: MatPaginator;
  @ViewChild(MatSort) sort!: MatSort;

  dataSource = new MatTableDataSource<LeadSheetTableData>([]);
  selection = new SelectionModel<LeadSheetTableData>(true, []);

  isLoading = false;
  isBulkDeleting = false;
  searchForm: FormGroup;

  displayedColumns: string[] = [
    'select',
    'title',
    'composer',
    'genre',
    'status',
    'price',
    'hasFiles',
    'createdAt',
    'updatedAt',
    'actions'
  ];

  // PDF viewing state
  viewingFileIds = new Set<string>();

  // Filter options
  statusOptions = [
    { value: 'all', label: 'All Status' },
    { value: LeadSheetStatus.Draft, label: 'Draft' },
    { value: LeadSheetStatus.Ready, label: 'Ready' },
    { value: LeadSheetStatus.Published, label: 'Published' }
  ];

  genreOptions = [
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

  fileStatusOptions = [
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
    this.setupTableFeatures();
  }

  private setupTableFeatures(): void {
    // Setup paginator and sort after view init
    setTimeout(() => {
      this.dataSource.paginator = this.paginator;
      this.dataSource.sort = this.sort;

      // Custom sort data accessor
      this.dataSource.sortingDataAccessor = (data, sortHeaderId) => {
        switch (sortHeaderId) {
          case 'title': return data.title.toLowerCase();
          case 'composer': return data.composer.toLowerCase();
          case 'genre': return data.genre;
          case 'status': return data.status;
          case 'price': return data.price || 0;
          case 'createdAt': return new Date(data.createdAt || '').getTime();
          case 'updatedAt': return new Date(data.updatedAt || '').getTime();
          case 'hasFiles': return data.hasConfirmedFiles ? 1 : 0;
          default: return '';
        }
      };

      // Custom filter predicate
      this.dataSource.filterPredicate = (data: LeadSheetTableData, filter: string): boolean => {
        const searchData = JSON.parse(filter);

        // Search term filter
        const matchesSearch: boolean = !searchData.search ||
          data.title.toLowerCase().includes(searchData.search.toLowerCase()) ||
          data.composer.toLowerCase().includes(searchData.search.toLowerCase()) ||
          (data.description?.toLowerCase().includes(searchData.search.toLowerCase()) || false) ||
          data.tags.some((tag: string) => tag.toLowerCase().includes(searchData.search.toLowerCase()));

        // Status filter
        const matchesStatus: boolean = searchData.status === 'all' || data.status === searchData.status;

        // Genre filter
        const matchesGenre: boolean = searchData.genre === 'all' || data.genre === searchData.genre;

        // File status filter
        const matchesFiles: boolean = searchData.hasFiles === 'all' ||
          (searchData.hasFiles === 'hasFiles' && Boolean(data.hasConfirmedFiles)) ||
          (searchData.hasFiles === 'noFiles' && !data.hasConfirmedFiles) ||
          (searchData.hasFiles === 'hasPdf' && Boolean(data.hasConfirmedFiles && data.mainFileId)) ||
          (searchData.hasFiles === 'noPdf' && Boolean(!data.hasConfirmedFiles || !data.mainFileId));

        return matchesSearch && matchesStatus && matchesGenre && matchesFiles;
      };
    });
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
          this.dataSource.data = [...this.originalData];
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
    this.dataSource.filter = JSON.stringify(formValue);

    if (this.dataSource.paginator) {
      this.dataSource.paginator.firstPage();
    }
  }

  // Selection methods
  isAllSelected(): boolean {
    const numSelected = this.selection.selected.length;
    const numRows = this.dataSource.data.length;
    return numSelected === numRows;
  }

  masterToggle(): void {
    this.isAllSelected() ?
      this.selection.clear() :
      this.dataSource.data.forEach(row => this.selection.select(row));
  }

  getSelectedCount(): number {
    return this.selection.selected.length;
  }

  // Bulk actions
  bulkDelete(): void {
    const selectedLeadsheets = this.selection.selected;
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
        const deletePromises = selectedLeadsheets.map(leadsheet =>
          this.leadsheetService.deleteLeadsheet(leadsheet.id).toPromise()
        );

        Promise.all(deletePromises)
          .then(() => {
            this.notificationService.success(
              `${selectedLeadsheets.length} lead sheet(s) deleted successfully`,
              'Bulk Delete Successful'
            );
            this.selection.clear();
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
    const selectedLeadsheets = this.selection.selected.filter(ls => ls.status === LeadSheetStatus.Ready);
    if (selectedLeadsheets.length === 0) {
      this.notificationService.warning('No ready leadsheets selected for publishing');
      return;
    }

    this.isLoading = true;

    const publishPromises = selectedLeadsheets.map(leadsheet =>
      this.leadsheetService.publishLeadsheet(leadsheet.id).toPromise()
    );

    Promise.all(publishPromises)
      .then(() => {
        this.notificationService.success(
          `${selectedLeadsheets.length} leadsheet(s) published successfully`,
          'Bulk Publish Successful'
        );
        this.selection.clear();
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

  // PDF Actions
  async onViewPdf(leadsheet: LeadSheetDto): Promise<void> {
    if (!leadsheet.mainFileId) {
      this.notificationService.warning('No PDF file available for this leadsheet');
      return;
    }

    try {
      this.viewingFileIds.add(leadsheet.mainFileId);
      await this.fileViewerService.viewPdf(
        leadsheet.mainFileId,
        `${leadsheet.title} - ${leadsheet.composer}.pdf`,
        { fallbackToDownload: true }
      );
    } catch (error) {
      console.error('Error viewing PDF:', error);
      this.notificationService.error(
        error instanceof Error ? error.message : 'Failed to open PDF. Please try again.',
        'PDF View Error'
      );
    } finally {
      this.viewingFileIds.delete(leadsheet.mainFileId!);
    }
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
        composer: leadsheet.composer || 'Unknown'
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

  // Navigation methods
  onCreateNew(): void {
    this.router.navigate(['/leadsheets/create']);
  }

  onViewDetail(leadsheet: LeadSheetDto): void {
    this.router.navigate(['/leadsheets', leadsheet.id]);
  }

  onEdit(leadsheet: LeadSheetDto): void {
    this.router.navigate(['/leadsheets/edit', leadsheet.id]);
  }

  onPublish(leadsheet: LeadSheetDto): void {
    this.leadsheetService.publishLeadsheet(leadsheet.id)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: () => {
          this.notificationService.success('Leadsheet published successfully');
          this.loadLeadsheets();
        },
        error: (error) => {
          console.error('Error publishing leadsheet:', error);
          this.notificationService.error('Failed to publish leadsheet');
        }
      });
  }

  onDelete(leadsheet: LeadSheetDto): void {
    // Prevent multiple delete dialogs
    if (this.isLoading) return;

    this.messageBoxService.showDelete(
      'Delete Lead Sheet',
      `Are you sure you want to delete "<strong>${leadsheet.title}</strong>"? This action cannot be undone.`,
      { leadsheet }
    ).subscribe(result => {
      if (result.confirmed) {
        this.isLoading = true;
        this.leadsheetService.deleteLeadsheet(leadsheet.id)
          .pipe(takeUntil(this.destroy$))
          .subscribe({
            next: () => {
              this.notificationService.success(
                `Lead sheet "${leadsheet.title}" deleted successfully`,
                'Delete Successful'
              );
              this.loadLeadsheets();
            },
            error: (error) => {
              console.error('Error deleting leadsheet:', error);
              this.notificationService.error(
                'Failed to delete leadsheet. Please try again.',
                'Delete Failed'
              );
              this.isLoading = false;
            },
            complete: () => {
              this.isLoading = false;
            }
          });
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

  exportSelected(): void {
    const selectedData = this.selection.selected;
    if (selectedData.length === 0) {
      this.notificationService.warning('No leadsheets selected for export');
      return;
    }

    // Simple CSV export
    const csvData = this.convertToCSV(selectedData);
    this.downloadCSV(csvData, 'leadsheets-export.csv');
  }

  private convertToCSV(data: LeadSheetDto[]): string {
    const headers = ['Title', 'Composer', 'Genre', 'Status', 'Price', 'Has Files', 'Created At'];
    const csvArray = [headers.join(',')];

    data.forEach(item => {
      const row = [
        `"${item.title}"`,
        `"${item.composer}"`,
        `"${item.genre}"`,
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
