import { CommonModule } from '@angular/common';
import { Component, ElementRef, EventEmitter, Input, Output, ViewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';

export interface FileUploadResult {
  file: File;
  previewUrl: string;
}

@Component({
  selector: 'app-file-upload-dialog',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="upload-dialog-overlay" *ngIf="isOpen" (click)="onOverlayClick($event)">
      <div class="upload-dialog" (click)="$event.stopPropagation()">
        <div class="dialog-header">
          <h3>{{ title }}</h3>
          <button class="close-btn" (click)="closeDialog()" type="button">&times;</button>
        </div>
        
        <div class="dialog-content">
          <!-- File Drop Zone -->
          <div 
            class="file-drop-zone"
            [class.dragover]="isDragOver"
            (drop)="onDrop($event)"
            (dragover)="onDragOver($event)"
            (dragleave)="onDragLeave($event)"
            (click)="triggerFileInput()"
          >
            <div class="drop-zone-content" *ngIf="!selectedFile">
              <div class="upload-icon">📁</div>
              <p class="drop-text">Drop your image here or click to browse</p>
              <p class="file-info">{{ acceptedFormats }} • Max {{ maxSizeMB }}MB</p>
            </div>
            
            <!-- File Preview -->
            <div class="file-preview" *ngIf="selectedFile">
              <img [src]="previewUrl" [alt]="selectedFile.name" class="preview-image">
              <div class="file-details">
                <p class="file-name">{{ selectedFile.name }}</p>
                <p class="file-size">{{ formatFileSize(selectedFile.size) }}</p>
              </div>
              <button class="remove-file-btn" (click)="removeFile()" type="button">&times;</button>
            </div>
          </div>
          
          <!-- Hidden file input -->
          <input 
            #fileInput
            type="file" 
            [accept]="acceptedMimeTypes" 
            (change)="onFileSelected($event)"
            hidden
          >
          
          <!-- Error message -->
          <div class="error-message" *ngIf="errorMessage">
            {{ errorMessage }}
          </div>
          
          <!-- Upload progress -->
          <div class="upload-progress" *ngIf="isUploading">
            <div class="progress-bar">
              <div class="progress-fill" [style.width.%]="uploadProgress"></div>
            </div>
            <p class="progress-text">{{ uploadProgress }}% uploaded</p>
          </div>
        </div>
        
        <div class="dialog-footer">
          <button class="btn-secondary" (click)="closeDialog()" type="button" [disabled]="isUploading">
            Cancel
          </button>
          <button 
            class="btn-primary" 
            (click)="confirmUpload()" 
            type="button"
            [disabled]="!selectedFile || isUploading"
          >
            {{ isUploading ? 'Uploading...' : 'Upload' }}
          </button>
        </div>
      </div>
    </div>
  `,
  styleUrls: ['./file-upload-dialog.component.css']
})
export class FileUploadDialogComponent {
  @Input() isOpen = false;
  @Input() title = 'Upload File';
  @Input() acceptedFormats = 'PNG, JPG, JPEG, WebP';
  @Input() acceptedMimeTypes = 'image/*';
  @Input() maxSizeMB = 5;
  @Input() uploadProgress = 0;
  @Input() isUploading = false;

  @Output() fileSelected = new EventEmitter<FileUploadResult>();
  @Output() uploadConfirmed = new EventEmitter<FileUploadResult>();
  @Output() dialogClosed = new EventEmitter<void>();

  @ViewChild('fileInput') fileInput!: ElementRef<HTMLInputElement>;

  selectedFile: File | null = null;
  previewUrl: string | null = null;
  errorMessage: string | null = null;
  isDragOver = false;

  private readonly allowedMimeTypes = [
    'image/jpeg',
    'image/jpg', 
    'image/png',
    'image/webp'
  ];

  onOverlayClick(event: Event): void {
    if (event.target === event.currentTarget) {
      this.closeDialog();
    }
  }

  closeDialog(): void {
    if (!this.isUploading) {
      this.resetDialog();
      this.dialogClosed.emit();
    }
  }

  triggerFileInput(): void {
    if (!this.isUploading) {
      this.fileInput.nativeElement.click();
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

  onDrop(event: DragEvent): void {
    event.preventDefault();
    event.stopPropagation();
    this.isDragOver = false;

    const files = event.dataTransfer?.files;
    if (files && files.length > 0) {
      this.processFile(files[0]);
    }
  }

  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    if (input.files && input.files.length > 0) {
      this.processFile(input.files[0]);
    }
  }

  private processFile(file: File): void {
    this.errorMessage = null;

    // Validate file type
    if (!this.allowedMimeTypes.includes(file.type)) {
      this.errorMessage = `Invalid file type. Please select ${this.acceptedFormats} files only.`;
      return;
    }

    // Validate file size
    const maxSizeBytes = this.maxSizeMB * 1024 * 1024;
    if (file.size > maxSizeBytes) {
      this.errorMessage = `File is too large. Maximum size is ${this.maxSizeMB}MB.`;
      return;
    }

    this.selectedFile = file;
    this.createPreview(file);

    const result: FileUploadResult = {
      file: file,
      previewUrl: this.previewUrl!
    };

    this.fileSelected.emit(result);
  }

  private createPreview(file: File): void {
    if (this.previewUrl) {
      URL.revokeObjectURL(this.previewUrl);
    }

    this.previewUrl = URL.createObjectURL(file);
  }

  removeFile(): void {
    if (this.previewUrl) {
      URL.revokeObjectURL(this.previewUrl);
    }
    
    this.selectedFile = null;
    this.previewUrl = null;
    this.errorMessage = null;
    
    // Reset file input
    if (this.fileInput) {
      this.fileInput.nativeElement.value = '';
    }
  }

  confirmUpload(): void {
    if (this.selectedFile && this.previewUrl) {
      const result: FileUploadResult = {
        file: this.selectedFile,
        previewUrl: this.previewUrl
      };
      this.uploadConfirmed.emit(result);
    }
  }

  formatFileSize(bytes: number): string {
    if (bytes === 0) return '0 Bytes';
    
    const k = 1024;
    const sizes = ['Bytes', 'KB', 'MB', 'GB'];
    const i = Math.floor(Math.log(bytes) / Math.log(k));
    
    return parseFloat((bytes / Math.pow(k, i)).toFixed(2)) + ' ' + sizes[i];
  }

  private resetDialog(): void {
    this.removeFile();
    this.errorMessage = null;
    this.isDragOver = false;
  }

  ngOnDestroy(): void {
    if (this.previewUrl) {
      URL.revokeObjectURL(this.previewUrl);
    }
  }
}
