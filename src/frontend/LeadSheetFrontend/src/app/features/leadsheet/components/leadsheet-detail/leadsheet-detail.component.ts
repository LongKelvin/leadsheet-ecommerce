import { Component, OnInit, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, Router } from '@angular/router';
import { Subject, takeUntil } from 'rxjs';

import { LeadsheetService } from '../../../../core/services/leadsheet.service';
import { FileViewerService } from '../../../../core/services/file-viewer.service';
import { NotificationService } from '../../../../core/services/notification.service';
import { LeadSheetDto } from '../../../../core/models/leadsheet.models';
import { LeadSheetStatus } from '../../../../core/enums/leadsheet.enums';

@Component({
  selector: 'app-leadsheet-detail',
  standalone: true,
  templateUrl: './leadsheet-detail.component.html',
  styleUrls: ['./leadsheet-detail.component.css'],
  imports: [
    CommonModule
  ]
})
export class LeadsheetDetailComponent implements OnInit, OnDestroy {
  private destroy$ = new Subject<void>();
  
  leadsheet: LeadSheetDto | null = null;
  isLoading = true;
  error: string | null = null;
  
  // Expose enum for template
  LeadSheetStatus = LeadSheetStatus;

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private leadsheetService: LeadsheetService,
    private fileViewerService: FileViewerService,
    private notificationService: NotificationService
  ) {}

  ngOnInit(): void {
    this.route.params
      .pipe(takeUntil(this.destroy$))
      .subscribe(params => {
        const id = params['id'];
        if (id) {
          this.loadLeadsheet(id);
        }
      });
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  private async loadLeadsheet(id: string): Promise<void> {
    this.isLoading = true;
    this.error = null;
    
    try {
      // Check if this is a mock/test ID
      if (id.includes('mock') || id.includes('test')) {
        console.log('Loading mock leadsheet data for testing');
        this.loadMockLeadsheet(id);
        return;
      }
      
      const result = await this.leadsheetService.getLeadsheet(id).toPromise();
      this.leadsheet = result || null;
    } catch (error) {
      console.error('Error loading leadsheet:', error);
      this.error = error instanceof Error ? error.message : 'Failed to load leadsheet';
    } finally {
      this.isLoading = false;
    }
  }

  /**
   * Load mock data for testing the component
   */
  private loadMockLeadsheet(id: string): void {
    console.log('Creating mock leadsheet data');
    
    // Create mock leadsheet data that matches the LeadSheetDto interface
    this.leadsheet = {
      id: id,
      title: 'Test Leadsheet - Autumn Leaves',
      composer: 'Joseph Kosma',
      arranger: 'Test Arranger',
      genre: 'Jazz',
      keySignature: 'Bb Major',
      tempo: 120,
      timeSignature: '4/4',
      difficulty: 'Intermediate',
      description: 'This is a mock leadsheet for testing the detail component. It contains sample data to verify that the UI is working correctly.',
      price: 4.99,
      durationSeconds: 240,
      status: LeadSheetStatus.Published,
      hasConfirmedFiles: true,
      isPublished: true,
      publishedAt: new Date('2024-01-15'),
      createdBy: 'test-user-id',
      createdAt: new Date('2024-01-10'),
      updatedAt: new Date('2024-01-15'),
      version: 1,
      
      // Mock file references
      mainFileId: 'mock-main-file-id-12345',
      mainFileObjectKey: 'leadsheets/test/main/autumn-leaves.pdf',
      audioPreviewFileId: 'mock-audio-file-id-67890',
      audioPreviewUrl: 'https://example.com/preview.mp3',
      thumbnailFileId: 'mock-thumbnail-id-11111',
      thumbnailUrl: 'https://example.com/thumbnail.jpg',
      
      // Statistics
      downloadCount: 42,
      ratingAverage: 4.5,
      ratingCount: 8,
      
      // Tags
      tags: ['jazz', 'standard', 'ballad']
    } as any; // Type assertion to avoid strict type checking for mock data
    
    this.isLoading = false;
    console.log('Mock leadsheet loaded:', this.leadsheet);
  }

  async viewPdf(): Promise<void> {
    if (!this.leadsheet?.mainFileId) {
      this.notificationService.showError('No PDF file available');
      return;
    }

    // Check if this is a mock file ID
    if (this.leadsheet.mainFileId.includes('mock')) {
      console.log('Mock PDF viewing - would normally open PDF viewer');
      this.notificationService.showSuccess('Mock PDF viewer: This would open the PDF in a new window');
      
      // Simulate opening a new window with mock content
      const mockWindow = window.open('about:blank', `leadsheet_${this.leadsheet.id}`, 
        'width=800,height=600,toolbar=yes,scrollbars=yes,resizable=yes');
      
      if (mockWindow) {
        mockWindow.document.write(`
          <html>
            <head><title>${this.leadsheet.title} - ${this.leadsheet.composer}</title></head>
            <body style="font-family: Arial, sans-serif; padding: 20px; background: #f5f5f5;">
              <h1>Mock PDF Viewer</h1>
              <h2>${this.leadsheet.title}</h2>
              <p><strong>Composer:</strong> ${this.leadsheet.composer}</p>
              <p><strong>Key:</strong> ${this.leadsheet.keySignature}</p>
              <p><strong>Tempo:</strong> ${this.leadsheet.tempo} BPM</p>
              <div style="background: white; border: 1px solid #ccc; padding: 20px; margin: 20px 0; text-align: center;">
                <h3>Sheet Music Would Display Here</h3>
                <p>This is a mock PDF viewer for testing purposes.</p>
                <p>In the real application, this would show the actual PDF content.</p>
              </div>
              <p><em>File ID: ${this.leadsheet.mainFileId}</em></p>
            </body>
          </html>
        `);
        mockWindow.focus();
      }
      return;
    }

    try {
      const fileName = `${this.leadsheet.title} - ${this.leadsheet.composer}.pdf`;
      
      await this.fileViewerService.viewPdf(
        this.leadsheet.mainFileId,
        fileName,
        {
          windowName: `leadsheet_${this.leadsheet.id}`,
          fallbackToDownload: true
        }
      );
      
      this.notificationService.showSuccess('Opening PDF viewer in a new window');
    } catch (error) {
      console.error('Error viewing PDF:', error);
      this.notificationService.showError('Failed to open PDF viewer. You can try downloading the file instead.');
    }
  }

  async downloadPdf(): Promise<void> {
    if (!this.leadsheet?.mainFileId) {
      this.notificationService.showError('No PDF file available');
      return;
    }

    try {
      const fileName = `${this.leadsheet.title} - ${this.leadsheet.composer}.pdf`;
      
      await this.fileViewerService.downloadFile(
        this.leadsheet.mainFileId,
        fileName
      );
      
      this.notificationService.showSuccess('Download started');
    } catch (error) {
      console.error('Error downloading file:', error);
      this.notificationService.showError('Failed to download file. Please try again.');
    }
  }

  goBack(): void {
    this.router.navigate(['/leadsheets']);
  }

  editLeadsheet(): void {
    if (this.leadsheet?.id) {
      // Navigate to edit page when implemented
      this.notificationService.showSuccess('Edit functionality will be available soon');
    }
  }

  getStatusColor(status: LeadSheetStatus): string {
    switch (status) {
      case LeadSheetStatus.Draft: return 'text-yellow-600';
      case LeadSheetStatus.Ready: return 'text-blue-600';
      case LeadSheetStatus.Published: return 'text-green-600';
      case LeadSheetStatus.Archived: return 'text-gray-600';
      default: return 'text-gray-600';
    }
  }

  getStatusIcon(status: LeadSheetStatus): string {
    switch (status) {
      case LeadSheetStatus.Draft: return 'edit';
      case LeadSheetStatus.Ready: return 'check-circle';
      case LeadSheetStatus.Published: return 'public';
      case LeadSheetStatus.Archived: return 'archive';
      default: return 'help';
    }
  }
}