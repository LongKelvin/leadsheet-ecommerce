import { CommonModule } from '@angular/common';
import { Component, OnInit, OnDestroy } from '@angular/core';
import { ReactiveFormsModule, FormBuilder, FormGroup, Validators } from '@angular/forms';
import { Router, ActivatedRoute } from '@angular/router';
import { BehaviorSubject, Observable, Subject, of } from 'rxjs';
import { takeUntil, switchMap, finalize, catchError } from 'rxjs/operators';
import { LeadsheetService } from '../../../../core/services/leadsheet.service';
import { LeadsheetUploadService } from '../../../../core/services/file-upload.service';
import { AuthService } from '../../../../core/services/auth.service';
import { FileViewerService } from '../../../../core/services/file-viewer.service';
import { LeadSheetDto, FileUploadResult, UpdateLeadSheetRequest } from '../../../../core/models/leadsheet.models';

interface UploadedFiles {
  pdf: File | null;
  audio: File | null;
}

interface UploadProgress {
  pdf: number | null;
  audio: number | null;
}

interface UploadErrors {
  pdf: string | null;
  audio: string | null;
}

type EditStep = 'form' | 'upload' | 'complete';

interface EditSubmissionState {
  currentStep: EditStep;
  progress: number;
  isSubmitting: boolean;
  error: string | null;
  success: boolean;
}

@Component({
  selector: 'app-leadsheet-edit',
  standalone: true,
  templateUrl: './leadsheet-edit.component.html',
  styleUrls: ['./leadsheet-edit.component.css'],
  imports: [CommonModule, ReactiveFormsModule],
})
export class LeadsheetEditComponent implements OnInit, OnDestroy {
  private destroy$ = new Subject<void>();
  private submissionStateSubject = new BehaviorSubject<EditSubmissionState>({
    currentStep: 'form',
    progress: 0,
    isSubmitting: false,
    error: null,
    success: false
  });

  // Component state
  leadsheetForm: FormGroup;
  submissionState$ = this.submissionStateSubject.asObservable();

  // Original leadsheet data
  originalLeadsheet: LeadSheetDto | null = null;
  leadsheetId: string | null = null;

  // File upload state
  uploadedFiles: UploadedFiles = { pdf: null, audio: null };
  uploadProgress: UploadProgress = { pdf: null, audio: null };
  uploadErrors: UploadErrors = { pdf: null, audio: null };
  isDragOver = false;

  // Loading states
  isLoading = true;
  isUpdating = false;
  isUploading = false;

  // Current PDF file info
  currentPdfFile: {
    fileId: string;
    fileName: string;
    fileSize: number;
    downloadUrl?: string;
  } | null = null;

  constructor(
    private fb: FormBuilder,
    private router: Router,
    private route: ActivatedRoute,
    private leadsheetService: LeadsheetService,
    private uploadService: LeadsheetUploadService,
    private authService: AuthService,
    private fileViewerService: FileViewerService
  ) {
    this.leadsheetForm = this.createForm();
  }

  ngOnInit(): void {
    // Get leadsheet ID from route
    this.leadsheetId = this.route.snapshot.paramMap.get('id');

    if (!this.leadsheetId) {
      this.router.navigate(['/leadsheets']);
      return;
    }

    this.loadLeadsheet();
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  private createForm(): FormGroup {
    return this.fb.group({
      title: ['', [Validators.required, Validators.minLength(1)]],
      composer: ['', [Validators.required, Validators.minLength(1)]],
      genre: ['', Validators.required],
      keySignature: ['', Validators.required],
      difficulty: ['', Validators.required],
      tempo: [null, [Validators.min(40), Validators.max(300)]],
      price: [null, [Validators.required, Validators.min(0)]],
      description: ['']
    });
  }

  private loadLeadsheet(): void {
    if (!this.leadsheetId) return;

    this.isLoading = true;

    this.leadsheetService.getLeadsheet(this.leadsheetId)
      .pipe(
        takeUntil(this.destroy$),
        finalize(() => this.isLoading = false)
      )
      .subscribe({
        next: (leadsheet: LeadSheetDto) => {
          this.originalLeadsheet = leadsheet;
          this.populateForm(leadsheet);
          this.loadCurrentPdfInfo(leadsheet);
        },
        error: (error: any) => {
          console.error('Error loading leadsheet:', error);
          this.updateSubmissionState({ error: 'Failed to load leadsheet. Please try again.' });
          // Redirect back to list after a delay
          setTimeout(() => this.router.navigate(['/leadsheets']), 3000);
        }
      });
  }

  private populateForm(leadsheet: LeadSheetDto): void {
    this.leadsheetForm.patchValue({
      title: leadsheet.title,
      composer: leadsheet.composer,
      genre: leadsheet.genre,
      keySignature: leadsheet.keySignature,
      difficulty: leadsheet.difficulty,
      tempo: leadsheet.tempo,
      price: leadsheet.price,
      description: leadsheet.description
    });
  }

  private loadCurrentPdfInfo(leadsheet: LeadSheetDto): void {
    if (leadsheet.mainFileId) {
      this.currentPdfFile = {
        fileId: leadsheet.mainFileId,
        fileName: `${leadsheet.title}.pdf`,
        fileSize: 0 // We don't have size info from the leadsheet
      };
    }
  }

  // Form validation helpers
  isFieldInvalid(fieldName: string): boolean {
    const field = this.leadsheetForm.get(fieldName);
    return !!(field && field.invalid && (field.dirty || field.touched));
  }

  // Step management
  getStepClasses(step: EditStep): { [key: string]: boolean } {
    const currentStep = this.submissionStateSubject.value.currentStep;
    const stepOrder: EditStep[] = ['form', 'upload', 'complete'];
    const currentIndex = stepOrder.indexOf(currentStep);
    const stepIndex = stepOrder.indexOf(step);

    return {
      'step-active': currentStep === step,
      'step-completed': stepIndex < currentIndex,
      'step-pending': stepIndex > currentIndex
    };
  }

  private updateSubmissionState(updates: Partial<EditSubmissionState>): void {
    const currentState = this.submissionStateSubject.value;
    this.submissionStateSubject.next({ ...currentState, ...updates });
  }

  // Form submission
  onSubmit(): void {
    if (this.leadsheetForm.invalid) {
      this.leadsheetForm.markAllAsTouched();
      return;
    }

    // Check if any changes were made
    if (!this.hasFormChanges() && !this.uploadedFiles.pdf) {
      this.updateSubmissionState({
        error: 'No changes detected. Please modify some fields or upload a new file.'
      });
      return;
    }

    this.updateSubmissionState({
      currentStep: 'upload',
      progress: 33,
      error: null
    });
  }

  private hasFormChanges(): boolean {
    if (!this.originalLeadsheet) return true;

    const formValues = this.leadsheetForm.value;
    return (
      formValues.title !== this.originalLeadsheet.title ||
      formValues.composer !== this.originalLeadsheet.composer ||
      formValues.genre !== this.originalLeadsheet.genre ||
      formValues.keySignature !== this.originalLeadsheet.keySignature ||
      formValues.difficulty !== this.originalLeadsheet.difficulty ||
      formValues.tempo !== this.originalLeadsheet.tempo ||
      formValues.price !== this.originalLeadsheet.price ||
      formValues.description !== this.originalLeadsheet.description
    );
  }

  // File upload handling
  onFileSelected(event: Event, fileType: 'pdf' | 'audio'): void {
    const input = event.target as HTMLInputElement;
    if (input.files && input.files.length > 0) {
      this.handleFileSelection(input.files[0], fileType);
    }
  }

  onDragOver(event: DragEvent): void {
    event.preventDefault();
    event.stopPropagation();
    this.isDragOver = true;
  }

  onDragLeave(event: DragEvent): void {
    event.preventDefault();
    event.stopPropagation();
    this.isDragOver = false;
  }

  onDrop(event: DragEvent, fileType: 'pdf' | 'audio'): void {
    event.preventDefault();
    event.stopPropagation();
    this.isDragOver = false;

    const files = event.dataTransfer?.files;
    if (files && files.length > 0) {
      this.handleFileSelection(files[0], fileType);
    }
  }

  private handleFileSelection(file: File, fileType: 'pdf' | 'audio'): void {
    // Clear previous errors
    this.uploadErrors[fileType] = null;

    // Validate file type and size
    const validation = this.validateFile(file, fileType);
    if (!validation.isValid) {
      this.uploadErrors[fileType] = validation.error || 'Invalid file';
      return;
    }

    // Store the file
    this.uploadedFiles[fileType] = file;
    this.uploadProgress[fileType] = null;
  }

  private validateFile(file: File, fileType: 'pdf' | 'audio'): { isValid: boolean; error?: string } {
    if (fileType === 'pdf') {
      if (!file.type.includes('pdf')) {
        return { isValid: false, error: 'Please select a PDF file.' };
      }
      if (file.size > 10 * 1024 * 1024) { // 10MB
        return { isValid: false, error: 'PDF file must be smaller than 10MB.' };
      }
    } else if (fileType === 'audio') {
      const allowedTypes = ['audio/mpeg', 'audio/wav', 'audio/ogg', 'audio/mp4'];
      if (!allowedTypes.some(type => file.type.includes(type))) {
        return { isValid: false, error: 'Please select an audio file (MP3, WAV, or OGG).' };
      }
      if (file.size > 50 * 1024 * 1024) { // 50MB
        return { isValid: false, error: 'Audio file must be smaller than 50MB.' };
      }
    }

    return { isValid: true };
  }

  removeFile(fileType: 'pdf' | 'audio'): void {
    this.uploadedFiles[fileType] = null;
    this.uploadProgress[fileType] = null;
    this.uploadErrors[fileType] = null;
  }

  formatFileSize(bytes: number): string {
    if (bytes === 0) return '0 Bytes';
    const k = 1024;
    const sizes = ['Bytes', 'KB', 'MB', 'GB'];
    const i = Math.floor(Math.log(bytes) / Math.log(k));
    return parseFloat((bytes / Math.pow(k, i)).toFixed(2)) + ' ' + sizes[i];
  }

  // File upload and update process
  uploadFiles(): void {
    if (!this.leadsheetId) return;

    this.isUploading = true;
    this.updateSubmissionState({ progress: 66 });

    // If no new PDF file, just update the leadsheet metadata
    if (!this.uploadedFiles.pdf) {
      this.updateLeadsheetMetadata();
      return;
    }

    // Simulate upload progress for new PDF
    this.simulateUploadProgress('pdf').then(() => {
      this.updateLeadsheetWithNewFile();
    }).catch((error) => {
      this.uploadErrors.pdf = error.message;
      this.isUploading = false;
      this.updateSubmissionState({
        error: 'Failed to upload PDF file. Please try again.',
        progress: 33
      });
    });
  }

  private simulateUploadProgress(fileType: 'pdf' | 'audio'): Promise<void> {
    return new Promise((resolve, reject) => {
      let progress = 0;
      const interval = setInterval(() => {
        progress += Math.random() * 15;
        this.uploadProgress[fileType] = Math.min(Math.round(progress), 95);

        if (progress >= 95) {
          clearInterval(interval);
          this.uploadProgress[fileType] = 100;
          setTimeout(() => resolve(), 500);
        }
      }, 200);

      // Simulate potential failure (5% chance)
      setTimeout(() => {
        if (Math.random() < 0.05) {
          clearInterval(interval);
          reject(new Error('Upload failed. Please try again.'));
        }
      }, 1000);
    });
  }

  private updateLeadsheetMetadata(): void {
    if (!this.leadsheetId) return;

    const updateData: UpdateLeadSheetRequest = {
      title: this.leadsheetForm.value.title,
      composer: this.leadsheetForm.value.composer,
      genreId: this.leadsheetForm.value.genreId,
      musicalKeyId: this.leadsheetForm.value.musicalKeyId,
      difficulty: this.leadsheetForm.value.difficulty,
      tempo: this.leadsheetForm.value.tempo,
      price: this.leadsheetForm.value.price,
      description: this.leadsheetForm.value.description,
      arranger: this.leadsheetForm.value.arranger,
      timeSignature: this.leadsheetForm.value.timeSignature,
      tags: this.leadsheetForm.value.tags || []
    };

    console.log('Updating leadsheet with data:', updateData);

    this.leadsheetService.updateLeadsheet(this.leadsheetId, updateData)
      .pipe(
        takeUntil(this.destroy$),
        finalize(() => {
          this.isUploading = false;
        })
      )
      .subscribe({
        next: (updatedLeadsheet: LeadSheetDto) => {
          this.originalLeadsheet = updatedLeadsheet;
          this.updateSubmissionState({
            currentStep: 'complete',
            progress: 100,
            success: true,
            error: null
          });
        },
        error: (error: any) => {
          console.error('Error updating leadsheet:', error);
          this.updateSubmissionState({
            error: 'Failed to update leadsheet. Please try again.',
            progress: 33
          });
        }
      });
  }

  private updateLeadsheetWithNewFile(): void {
    if (!this.leadsheetId || !this.uploadedFiles.pdf || !this.currentPdfFile?.fileId) return;

    console.log('Starting file replacement for leadsheet:', this.leadsheetId);
    console.log('New file:', this.uploadedFiles.pdf.name);
    console.log('Replacing file ID:', this.currentPdfFile.fileId);

    // Use the upload service to replace the file
    this.uploadService.replaceLeadsheetFile(
      this.leadsheetId,
      this.uploadedFiles.pdf,
      this.currentPdfFile.fileId
    )
    .pipe(
      takeUntil(this.destroy$),
      finalize(() => {
        this.isUploading = false;
      })
    )
    .subscribe({
      next: (uploadResult: FileUploadResult) => {
        console.log('File replacement successful:', uploadResult);

        // Update current file info with new details
        this.currentPdfFile = {
          fileId: uploadResult.fileId,
          fileName: uploadResult.fileName,
          fileSize: uploadResult.size,
          downloadUrl: uploadResult.downloadUrl
        };

        // Now update the leadsheet metadata
        this.updateLeadsheetMetadata();
      },
      error: (error: any) => {
        console.error('File replacement failed:', error);
        this.uploadErrors.pdf = error.message || 'File replacement failed';
        this.updateSubmissionState({
          error: 'Failed to replace PDF file. Please try again.',
          progress: 33
        });
      }
    });
  }

  // Navigation methods
  goBackToForm(): void {
    this.updateSubmissionState({
      currentStep: 'form',
      progress: 0,
      error: null
    });
  }

  cancel(): void {
    if (confirm('Are you sure you want to cancel? All unsaved changes will be lost.')) {
      this.router.navigate(['/leadsheets']);
    }
  }

  editAnother(): void {
    this.router.navigate(['/leadsheets']);
  }

  viewLeadsheet(): void {
    if (this.leadsheetId) {
      this.router.navigate(['/leadsheets', this.leadsheetId]);
    }
  }

  async downloadCurrentPdf(): Promise<void> {
    if (this.currentPdfFile?.fileId && this.originalLeadsheet?.title && this.originalLeadsheet?.id) {
      console.log('All required data available for current PDF download...');
      try {
        // Use fallback for empty composer
        const composer = this.originalLeadsheet.composer || 'Unknown';

        await this.fileViewerService.downloadLeadsheet({
          mainFileId: this.currentPdfFile.fileId,
          title: this.originalLeadsheet.title,
          composer: composer,
          id: this.originalLeadsheet.id
        });
        console.log('Current PDF download started successfully');
      } catch (error) {
        console.error('Failed to download current PDF:', error);
        // Fallback to opening in new tab if download fails
        if (this.currentPdfFile.downloadUrl) {
          window.open(this.currentPdfFile.downloadUrl, '_blank');
        } else {
          const downloadUrl = `/api/files/${this.currentPdfFile.fileId}`;
          window.open(downloadUrl, '_blank');
        }
      }
    } else {
      console.error('Missing required data for current PDF download:', {
        fileId: this.currentPdfFile?.fileId,
        title: this.originalLeadsheet?.title,
        composer: this.originalLeadsheet?.composer,
        id: this.originalLeadsheet?.id
      });

      // Fallback method
      if (this.currentPdfFile?.downloadUrl) {
        window.open(this.currentPdfFile.downloadUrl, '_blank');
      } else if (this.currentPdfFile?.fileId) {
        const downloadUrl = `/api/files/${this.currentPdfFile.fileId}`;
        window.open(downloadUrl, '_blank');
      }
    }
  }

  async downloadLeadsheet(): Promise<void> {

    if (this.originalLeadsheet?.mainFileId && this.originalLeadsheet?.title && this.originalLeadsheet?.id) {
      console.log('All required data available, attempting download...');
      try {
        // Use fallback for empty composer
        const composer = this.originalLeadsheet.composer || 'Unknown';

        await this.fileViewerService.downloadLeadsheet({
          mainFileId: this.originalLeadsheet.mainFileId,
          title: this.originalLeadsheet.title,
          composer: composer,
          id: this.originalLeadsheet.id
        });
        console.log('Leadsheet download started successfully');
      } catch (error) {
        console.error('Failed to download leadsheet:', error);
        // Fallback to opening in new tab if download fails
        const downloadUrl = `/api/files/${this.originalLeadsheet.mainFileId}`;
        window.open(downloadUrl, '_blank');
      }
    } else {
      console.error('Missing required data for download:', {
        mainFileId: this.originalLeadsheet?.mainFileId,
        title: this.originalLeadsheet?.title,
        composer: this.originalLeadsheet?.composer,
        id: this.originalLeadsheet?.id
      });
    }
  }
}
