import { CommonModule } from '@angular/common';
import { Component, OnInit, OnDestroy } from '@angular/core';
import { Router } from '@angular/router';
import { ReactiveFormsModule, FormBuilder, FormGroup } from '@angular/forms';
import { MatTableModule } from '@angular/material/table';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatChipsModule } from '@angular/material/chips';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatMenuModule } from '@angular/material/menu';
import { MatTooltipModule } from '@angular/material/tooltip';
import { MatSnackBarModule, MatSnackBar } from '@angular/material/snack-bar';
import { MatCardModule } from '@angular/material/card';
import { MatBadgeModule } from '@angular/material/badge';
import { Subject, takeUntil, debounceTime, distinctUntilChanged } from 'rxjs';

import { LeadsheetService } from '../../../../core/services/leadsheet.service';
import { FileViewerService } from '../../../../core/services/file-viewer.service';
import { LeadSheetDto } from '../../../../core/models/leadsheet.models';
import { LeadSheetStatus, Genre } from '../../../../core/enums/leadsheet.enums';
import { NotificationService } from '../../../../core/services/notification.service';
import { MessageBoxService } from '../../../../shared';

@Component({
  selector: 'app-leadsheet-list',
  standalone: true,
  templateUrl: './leadsheet-list.component.html',
  styleUrls: ['./leadsheet-list.component.css'],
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
    MatBadgeModule
  ]
})
export class LeadsheetListComponent implements OnInit, OnDestroy {
  leadsheets: LeadSheetDto[] = [];
  filteredLeadsheets: LeadSheetDto[] = [];
  isLoading = false;
  searchForm: FormGroup;
  displayedColumns: string[] = ['title', 'composer', 'genre', 'status', 'price', 'files', 'actions'];

  // PDF viewing state
  viewingFileIds = new Set<string>();

  // Enums for template
  LeadSheetStatus = LeadSheetStatus;
  Genre = Genre;

  private destroy$ = new Subject<void>();

  constructor(
    private router: Router,
    private fb: FormBuilder,
    private leadsheetService: LeadsheetService,
    private fileViewerService: FileViewerService,
    private snackBar: MatSnackBar,
    private notificationService: NotificationService,
    private messageBoxService: MessageBoxService
  ) {
    this.searchForm = this.fb.group({
      search: [''],
      status: ['all'],
      genre: ['all'],
      hasFiles: ['all']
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
          this.leadsheets = leadsheets.map(ls => ({
            ...ls,
            // Ensure all required properties are present
            tags: ls.tags || []
            // mainFileId already comes from the API via LeadSheetMapper.mapFromApi()
            // Don't override it with fake file IDs!
          }));
          this.filteredLeadsheets = [...this.leadsheets];
          this.isLoading = false;
        },
        error: (error) => {
          console.error('Error loading leadsheets:', error);
          this.snackBar.open('Failed to load leadsheets. Please try again.', 'Close', {
            duration: 5000
          });
          this.isLoading = false;
        }
      });
  }

  private setupSearch(): void {
    this.searchForm.valueChanges.subscribe(() => {
      this.applyFilters();
    });
  }

  private applyFilters(): void {
    const searchTerm = this.searchForm.get('search')?.value.toLowerCase() || '';
    const statusFilter = this.searchForm.get('status')?.value || 'all';
    const genreFilter = this.searchForm.get('genre')?.value || 'all';
    const hasFilesFilter = this.searchForm.get('hasFiles')?.value || 'all';

    this.filteredLeadsheets = this.leadsheets.filter(leadsheet => {
      const matchesSearch = leadsheet.title.toLowerCase().includes(searchTerm) ||
                           (leadsheet.composer?.toLowerCase().includes(searchTerm) || leadsheet.composerName?.toLowerCase().includes(searchTerm)) ||
                           leadsheet.description?.toLowerCase().includes(searchTerm) ||
                           leadsheet.tags.some(tag => tag.toLowerCase().includes(searchTerm));

      const matchesStatus = statusFilter === 'all' || leadsheet.status === statusFilter;
      const matchesGenre = genreFilter === 'all' || leadsheet.genre === genreFilter;
      const matchesFiles = hasFilesFilter === 'all' ||
                          (hasFilesFilter === 'hasFiles' && leadsheet.hasConfirmedFiles) ||
                          (hasFilesFilter === 'noFiles' && !leadsheet.hasConfirmedFiles);

      return matchesSearch && matchesStatus && matchesGenre && matchesFiles;
    });
  }

  // PDF Viewing Methods
  async onViewSheetMusic(leadsheet: LeadSheetDto): Promise<void> {
    if (!leadsheet.mainFileId) {
      this.snackBar.open('No sheet music file available', 'Close', {
        duration: 3000
      });
      return;
    }

    try {
      this.viewingFileIds.add(leadsheet.mainFileId);

      // Open PDF in a new window/tab for better viewing experience
      await this.fileViewerService.viewPdf(
        leadsheet.mainFileId,
        `${leadsheet.title} - ${leadsheet.composer || leadsheet.composerName} (Sheet Music)`,
        {
          windowFeatures: 'width=1200,height=800,scrollbars=yes,resizable=yes,toolbar=yes,menubar=yes,location=yes',
          fallbackToDownload: true
        }
      );

      this.snackBar.open('Sheet music opened in new window', 'Close', {
        duration: 2000
      });
    } catch (error) {
      console.error('Error viewing sheet music:', error);
      this.snackBar.open(
        error instanceof Error ? error.message : 'Failed to open sheet music. Please try again.',
        'Close',
        { duration: 5000 }
      );
    } finally {
      this.viewingFileIds.delete(leadsheet.mainFileId!);
    }
  }

  async onViewPdf(leadsheet: LeadSheetDto): Promise<void> {
    if (!leadsheet.mainFileId) {
      this.snackBar.open('No PDF file available for this leadsheet', 'Close', {
        duration: 3000
      });
      return;
    }

    try {
      this.viewingFileIds.add(leadsheet.mainFileId);
      await this.fileViewerService.viewPdf(
        leadsheet.mainFileId,
        `${leadsheet.title} - ${leadsheet.composer || leadsheet.composerName}.pdf`,
        { fallbackToDownload: true }
      );
    } catch (error) {
      console.error('Error viewing PDF:', error);
      this.snackBar.open(
        error instanceof Error ? error.message : 'Failed to open PDF. Please try again.',
        'Close',
        { duration: 5000 }
      );
    } finally {
      this.viewingFileIds.delete(leadsheet.mainFileId!);
    }
  }

  async onDownloadPdf(leadsheet: LeadSheetDto): Promise<void> {
    if (!leadsheet.mainFileId) {
      this.snackBar.open('No PDF file available for download', 'Close', {
        duration: 3000
      });
      return;
    }

    try {
      await this.fileViewerService.downloadFile(
        leadsheet.mainFileId,
        `${leadsheet.title} - ${leadsheet.composer || leadsheet.composerName}.pdf`
      );
      this.snackBar.open('Download started', 'Close', {
        duration: 2000
      });
    } catch (error) {
      console.error('Error downloading PDF:', error);
      this.snackBar.open(
        error instanceof Error ? error.message : 'Failed to download PDF. Please try again.',
        'Close',
        { duration: 5000 }
      );
    }
  }

  isViewingPdf(fileId?: string): boolean {
    return fileId ? this.viewingFileIds.has(fileId) : false;
  }

  // File Status Methods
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

  getFileStatusText(leadsheet: LeadSheetDto): string {
    if (leadsheet.hasConfirmedFiles && leadsheet.mainFileId) {
      return 'PDF Available';
    } else if (leadsheet.hasConfirmedFiles) {
      return 'Files Uploaded';
    } else {
      return 'No Files';
    }
  }

  canViewPdf(leadsheet: LeadSheetDto): boolean {
    return leadsheet.hasConfirmedFiles && !!leadsheet.mainFileId;
  }

  getStatusClass(status: LeadSheetStatus): string {
    switch (status) {
      case LeadSheetStatus.Draft: return 'status-draft';
      case LeadSheetStatus.Ready: return 'status-ready';
      case LeadSheetStatus.Published: return 'status-published';
      default: return '';
    }
  }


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
          this.notificationService.success(`Leadsheet "${leadsheet.title}" published successfully`);
          this.loadLeadsheets(); // Reload to get updated status
        },
        error: (error) => {
          console.error('Error publishing leadsheet:', error);
          this.notificationService.error('Failed to publish leadsheet');
        }
      });
  }

  onDelete(leadsheet: LeadSheetDto): void {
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

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }
}
