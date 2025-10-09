import { Injectable } from '@angular/core';
import { HttpClient, HttpErrorResponse, HttpHeaders, HttpResponse } from '@angular/common/http';
import { Observable, throwError, BehaviorSubject, of } from 'rxjs';
import { catchError, map, finalize, switchMap, tap } from 'rxjs/operators';
import { environment } from '../../../environments/environment';
import { FileUploadResult, PresignedUploadResponse } from '../models/leadsheet.models';
import { Genre } from '../enums/leadsheet.enums';

export interface Category {
  id: string;
  name: string;
  subcategories?: Subcategory[];
}

export interface Subcategory {
  id: string;
  name: string;
  categoryId: string;
}

export interface UploadProgress {
  percentage: number;
  loaded: number;
  total: number;
  status: 'pending' | 'uploading' | 'completed' | 'error';
  error?: string;
}

export interface LeadsheetUploadConfig {
  maxFileSize: number;
  allowedTypes: string[];
  chunkSize?: number;
}

@Injectable({
  providedIn: 'root'
})
export class LeadsheetUploadService {
  private readonly fileStorageUrl = `${environment.apiUrl}/api/files`;
  private readonly leadsheetUrl = `${environment.apiUrl}/api/leadsheets`;

  // File configuration
  private readonly fileConfigs: Record<string, LeadsheetUploadConfig> = {
    main: {
      maxFileSize: 10 * 1024 * 1024, // 10MB
      allowedTypes: ['application/pdf']
    },
    audio: {
      maxFileSize: 25 * 1024 * 1024, // 25MB
      allowedTypes: ['audio/mpeg', 'audio/wav', 'audio/mp4', 'audio/aac', 'audio/ogg']
    },
    thumbnail: {
      maxFileSize: 5 * 1024 * 1024, // 5MB
      allowedTypes: ['image/jpeg', 'image/png', 'image/webp']
    }
  };

  // Upload state management
  private uploadProgressSubject = new BehaviorSubject<UploadProgress | null>(null);
  public uploadProgress$ = this.uploadProgressSubject.asObservable();

  constructor(private http: HttpClient) {}

  /**
   * Load categories from backend or fallback to Genre enum
   */
  getCategories(): Observable<Category[]> {
    // Try to load from backend first, fallback to Genre enum
    return this.http.get<Category[]>(`${this.leadsheetUrl}/categories`)
      .pipe(
        catchError(() => {
          // Fallback to Genre enum if backend endpoint doesn't exist
          const categories: Category[] = Object.values(Genre).map(genre => ({
            id: genre.toLowerCase().replace(/[^a-z0-9]/g, '-'),
            name: genre,
            subcategories: []
          }));
          return of(categories);
        })
      );
  }

  /**
   * Validate file before upload
   */
  validateFile(file: File, fileType: 'main' | 'audio' | 'thumbnail'): { isValid: boolean; error?: string } {
    const config = this.fileConfigs[fileType];

    if (!config) {
      return { isValid: false, error: 'Invalid file type configuration' };
    }

    // Check file size
    if (file.size > config.maxFileSize) {
      return {
        isValid: false,
        error: `File size (${this.formatFileSize(file.size)}) exceeds maximum allowed size (${this.formatFileSize(config.maxFileSize)})`
      };
    }

    // Check file type
    if (!config.allowedTypes.includes(file.type)) {
      return {
        isValid: false,
        error: `Invalid file type. Accepted types: ${config.allowedTypes.join(', ')}`
      };
    }

    // Additional validation for empty files
    if (file.size === 0) {
      return { isValid: false, error: 'File cannot be empty' };
    }

    return { isValid: true };
  }

  /**
   * Get presigned upload URL for leadsheet file
   */
  getPresignedUploadUrl(leadsheetId: string, file: File, fileType: 'main' | 'audio' | 'thumbnail'): Observable<PresignedUploadResponse> {
    const request = {
      leadSheetId: leadsheetId,
      fileType: fileType,
      fileName: file.name,
      contentType: file.type,
      fileSize: file.size
    };

    return this.http.post<PresignedUploadResponse>(`${this.fileStorageUrl}/leadsheet/presign`, request)
      .pipe(catchError(this.handleError));
  }

  /**
   * Upload file to presigned URL with progress tracking
   */
  uploadFileToPresignedUrl(presignedUrl: string, file: File): Observable<UploadProgress> {
    return new Observable(observer => {
      const xhr = new XMLHttpRequest();

      // Reset progress
      this.uploadProgressSubject.next({
        percentage: 0,
        loaded: 0,
        total: file.size,
        status: 'pending'
      });

      xhr.upload.addEventListener('progress', (event) => {
        if (event.lengthComputable) {
          const percentage = Math.round((event.loaded / event.total) * 100);
          const progress: UploadProgress = {
            percentage,
            loaded: event.loaded,
            total: event.total,
            status: 'uploading'
          };

          this.uploadProgressSubject.next(progress);
          observer.next(progress);
        }
      });

      xhr.addEventListener('load', () => {
        if (xhr.status >= 200 && xhr.status < 300) {
          const completedProgress: UploadProgress = {
            percentage: 100,
            loaded: file.size,
            total: file.size,
            status: 'completed'
          };

          this.uploadProgressSubject.next(completedProgress);
          observer.next(completedProgress);
          observer.complete();
        } else {
          const errorProgress: UploadProgress = {
            percentage: 0,
            loaded: 0,
            total: file.size,
            status: 'error',
            error: `Upload failed with status: ${xhr.status}`
          };

          this.uploadProgressSubject.next(errorProgress);
          observer.error(new Error(`Upload failed with status: ${xhr.status}`));
        }
      });

      xhr.addEventListener('error', () => {
        const errorProgress: UploadProgress = {
          percentage: 0,
          loaded: 0,
          total: file.size,
          status: 'error',
          error: 'Network error during upload'
        };

        this.uploadProgressSubject.next(errorProgress);
        observer.error(new Error('Network error during upload'));
      });

      xhr.addEventListener('abort', () => {
        const errorProgress: UploadProgress = {
          percentage: 0,
          loaded: 0,
          total: file.size,
          status: 'error',
          error: 'Upload was cancelled'
        };

        this.uploadProgressSubject.next(errorProgress);
        observer.error(new Error('Upload was cancelled'));
      });

      xhr.open('PUT', presignedUrl);
      xhr.setRequestHeader('Content-Type', file.type);
      xhr.send(file);

      // Return cleanup function
      return () => {
        if (xhr.readyState !== XMLHttpRequest.DONE) {
          xhr.abort();
        }
      };
    });
  }

  /**
   * Confirm upload completion
   */
  confirmUpload(fileId: string, actualFileSize: number): Observable<FileUploadResult> {
    return this.http.post<FileUploadResult>(`${this.fileStorageUrl}/confirm-upload`, {
      fileId,
      fileSize: actualFileSize
    }).pipe(catchError(this.handleError));
  }

  /**
   * Complete upload workflow for leadsheet files
   */
  async uploadLeadsheetFile(
    leadsheetId: string,
    file: File,
    fileType: 'main' | 'audio' | 'thumbnail'
  ): Promise<FileUploadResult> {
    try {
      // 1. Validate file
      const validation = this.validateFile(file, fileType);
      if (!validation.isValid) {
        throw new Error(validation.error!);
      }

      // 2. Get presigned URL
      const presignResponse = await this.getPresignedUploadUrl(leadsheetId, file, fileType).toPromise();
      if (!presignResponse) {
        throw new Error('Failed to get presigned upload URL');
      }

      // 3. Upload file to presigned URL
      await new Promise<void>((resolve, reject) => {
        this.uploadFileToPresignedUrl(presignResponse.uploadUrl, file).subscribe({
          next: (progress) => {
            if (progress.status === 'completed') {
              resolve();
            } else if (progress.status === 'error') {
              reject(new Error(progress.error || 'Upload failed'));
            }
          },
          error: reject
        });
      });

      // 4. Confirm upload
      const result = await this.confirmUpload(presignResponse.fileId, file.size).toPromise();
      if (!result) {
        throw new Error('Failed to confirm upload');
      }

      return result;
    } catch (error) {
      this.uploadProgressSubject.next({
        percentage: 0,
        loaded: 0,
        total: file.size,
        status: 'error',
        error: error instanceof Error ? error.message : 'Unknown error'
      });
      throw error;
    }
  }

  /**
   * Reset upload progress
   */
  resetUploadProgress(): void {
    this.uploadProgressSubject.next(null);
  }

  /**
   * Format file size for display
   */
  formatFileSize(bytes: number): string {
    if (bytes === 0) return '0 Bytes';
    const k = 1024;
    const sizes = ['Bytes', 'KB', 'MB', 'GB'];
    const i = Math.floor(Math.log(bytes) / Math.log(k));
    return parseFloat((bytes / Math.pow(k, i)).toFixed(2)) + ' ' + sizes[i];
  }

  /**
   * Get file type icon class
   */
  getFileTypeIcon(fileType: string): string {
    if (fileType.startsWith('image/')) return 'fas fa-image';
    if (fileType.startsWith('audio/')) return 'fas fa-music';
    if (fileType === 'application/pdf') return 'fas fa-file-pdf';
    return 'fas fa-file';
  }

  /**
   * Check if file type is supported
   */
  isFileTypeSupported(file: File, fileType: 'main' | 'audio' | 'thumbnail'): boolean {
    const config = this.fileConfigs[fileType];
    return config?.allowedTypes.includes(file.type) || false;
  }

  /**
   * Replace an existing leadsheet file with a new one
   * This will upload the new file and update the leadsheet reference
   */
  replaceLeadsheetFile(leadsheetId: string, file: File, existingFileId: string): Observable<FileUploadResult> {
    console.log('Starting file replacement for leadsheet:', leadsheetId, 'existing file:', existingFileId);

    // Step 1: Generate presigned URL for file replacement using correct API format
    const replaceRequest = {
      existingFileId: existingFileId,
      newFileName: file.name,
      contentType: file.type,
      fileSize: file.size,
      metadata: JSON.stringify({
        leadsheetId: leadsheetId,
        purpose: 'main'
      })
    };

    return this.http.post<any>(`${this.fileStorageUrl}/replace`, replaceRequest)
      .pipe(
        switchMap((response: any) => {
          console.log('Got presigned URL for file replacement:', response);
          console.log('About to upload file:', {
            fileName: file.name,
            fileSize: file.size,
            fileType: file.type,
            uploadUrl: response.uploadUrl
          });

          // Step 2: Upload the new file to the presigned URL using the working method
          return new Observable(observer => {
            this.uploadFileToPresignedUrl(response.uploadUrl, file).subscribe({
              next: (progress) => {
                if (progress.status === 'completed') {
                  observer.next({ success: true });
                  observer.complete();
                } else if (progress.status === 'error') {
                  observer.error(new Error(progress.error || 'Upload failed'));
                }
              },
              error: (error) => observer.error(error)
            });
          }).pipe(
            switchMap(() => {
              console.log('File upload to MinIO completed successfully');

              // Step 3: Confirm the replacement to complete the workflow
              const confirmRequest = {
                newFileId: response.newFileId,
                leadsheetId: leadsheetId,
                confirmedAt: new Date().toISOString(),
                reason: 'User initiated file replacement'
              };

              console.log('Confirming file replacement with:', confirmRequest);

              return this.http.post(`${this.fileStorageUrl}/replace/confirm`, confirmRequest).pipe(
                map(() => ({
                  fileId: response.newFileId,
                  objectKey: response.objectKey,
                  fileName: file.name,
                  contentType: file.type,
                  size: file.size,
                  downloadUrl: `/api/files/${response.newFileId}`, // Construct download URL
                  uploadedAt: new Date()
                }))
              );
            })
          );
        }),
        catchError((error) => {
          console.error('File replacement failed:', error);
          return this.handleError(error);
        })
      );
  }

  /**
   * Upload file to a presigned URL
   */
  private uploadToPresignedUrl(presignedUrl: string, file: File): Observable<any> {
    console.log('Uploading to presigned URL:', {
      url: presignedUrl,
      fileName: file.name,
      fileType: file.type,
      fileSize: file.size
    });

    // Create headers with proper Content-Type - this must match what was used to generate the presigned URL
    const headers = new HttpHeaders({
      'Content-Type': file.type || 'application/octet-stream'
    });

    // Create a simple PUT request to upload to the presigned URL
    return this.http.put(presignedUrl, file, {
      headers,
      observe: 'response',
      responseType: 'text' // MinIO returns empty response for successful PUT
    }).pipe(
      tap((response: HttpResponse<string>) => {
        console.log('MinIO upload response:', {
          status: response.status,
          statusText: response.statusText
        });
      }),
      map((response: HttpResponse<string>) => {
        if (response.status === 200 || response.status === 204) {
          return { success: true };
        }
        throw new Error(`Upload failed with status: ${response.status}`);
      }),
      catchError((error: HttpErrorResponse) => {
        console.error('MinIO upload failed:', {
          status: error.status,
          statusText: error.statusText,
          error: error.error,
          url: error.url
        });

        // MinIO returns XML error responses, not JSON
        let errorMessage = 'File upload to storage failed';

        if (error.error && typeof error.error === 'string' && error.error.trim().startsWith('<?xml')) {
          // Try to extract error message from XML response
          const parser = new DOMParser();
          try {
            const xmlDoc = parser.parseFromString(error.error, 'text/xml');
            const messageElement = xmlDoc.querySelector('Message');
            if (messageElement && messageElement.textContent) {
              errorMessage = `MinIO Error: ${messageElement.textContent}`;
            } else {
              errorMessage = 'MinIO returned an XML error response';
            }
          } catch (parseError) {
            console.warn('Could not parse MinIO XML error response:', parseError);
            errorMessage = 'MinIO upload failed with XML error';
          }
        } else if (error.message) {
          errorMessage = error.message;
        }

        return throwError(() => new Error(errorMessage));
      })
    );
  }

  /**
   * Get max file size for file type
   */
  getMaxFileSize(fileType: 'main' | 'audio' | 'thumbnail'): number {
    return this.fileConfigs[fileType]?.maxFileSize || 0;
  }

  /**
   * Get allowed file types for file type
   */
  getAllowedFileTypes(fileType: 'main' | 'audio' | 'thumbnail'): string[] {
    return this.fileConfigs[fileType]?.allowedTypes || [];
  }

  private handleError(error: HttpErrorResponse): Observable<never> {
    let errorMessage = 'An unexpected error occurred';

    if (error.error instanceof ErrorEvent) {
      errorMessage = `Network error: ${error.error.message}`;
    } else {
      switch (error.status) {
        case 400:
          errorMessage = error.error?.message || 'Invalid request data';
          break;
        case 401:
          errorMessage = 'Authentication required. Please log in.';
          break;
        case 403:
          errorMessage = 'Access denied. You do not have permission to perform this action.';
          break;
        case 413:
          errorMessage = 'File too large. Please choose a smaller file.';
          break;
        case 415:
          errorMessage = 'Unsupported file type. Please choose a different file format.';
          break;
        case 422:
          errorMessage = 'Validation failed. Please check your input.';
          break;
        case 429:
          errorMessage = 'Too many requests. Please try again later.';
          break;
        case 500:
          errorMessage = 'Server error. Please try again later.';
          break;
        case 0:
          errorMessage = 'Network connection failed. Please check your internet connection.';
          break;
        default:
          errorMessage = `Error ${error.status}: ${error.statusText || 'Unknown error'}`;
      }
    }

    return throwError(() => new Error(errorMessage));
  }
}
