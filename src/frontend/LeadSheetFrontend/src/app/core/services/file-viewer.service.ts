import { Injectable } from '@angular/core';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Observable, throwError, firstValueFrom } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { environment } from '../../../environments/environment';

export interface SecureUrlResponse {
  url: string;
  expiresAt: string;
}

export interface FileViewerOptions {
  windowName?: string;
  windowFeatures?: string;
  fallbackToDownload?: boolean;
}

@Injectable({
  providedIn: 'root'
})
export class FileViewerService {
  private readonly fileStorageUrl = `${environment.apiUrl}/api/files`;

  constructor(private http: HttpClient) {}

  /**
   * Get a secure URL for viewing a file
   */
  getSecureUrl(fileId: string): Observable<SecureUrlResponse> {
    return this.http.get<SecureUrlResponse>(`${this.fileStorageUrl}/${fileId}/url`)
      .pipe(catchError(this.handleError));
  }

  /**
   * Get file as blob via authenticated request
   */
  private getFileBlob(fileId: string): Promise<Blob> {
    return firstValueFrom(
      this.http.get(`${this.fileStorageUrl}/${fileId}`, {
        responseType: 'blob'
      })
    );
  }

  /**
   * Open PDF file in a new window for viewing
   */
  async viewPdf(fileId: string, fileName?: string, options?: FileViewerOptions): Promise<Window | null> {
    try {
      // Get the file data via authenticated HTTP request
      const fileBlob = await this.getFileBlob(fileId);

      // Create a blob URL for viewing
      const blobUrl = URL.createObjectURL(fileBlob);

      const result = this.openFileInNewWindow(
        blobUrl,
        fileName || 'PDF Viewer',
        options
      );

      // Clean up the blob URL after a delay to prevent memory leaks
      setTimeout(() => URL.revokeObjectURL(blobUrl), 1000);

      return result;
    } catch (error) {
      console.error('Error viewing PDF:', error);
      throw error;
    }
  }

  /**
   * Download file directly
   */
  async downloadFile(fileId: string, fileName?: string): Promise<void> {
    console.log('downloadFile called with:', { fileId, fileName });

    try {
      // Get the file data via authenticated HTTP request
      console.log('Getting file blob...');
      const fileBlob = await this.getFileBlob(fileId);
      console.log('File blob received, size:', fileBlob.size);

      // Create a temporary anchor element to trigger download
      const link = document.createElement('a');
      const blobUrl = URL.createObjectURL(fileBlob);
      link.href = blobUrl;
      link.download = fileName || 'download';
      document.body.appendChild(link);
      console.log('Triggering download for:', link.download);
      link.click();
      document.body.removeChild(link);

      // Clean up the blob URL
      URL.revokeObjectURL(blobUrl);
      console.log('Download triggered successfully');
    } catch (error) {
      console.error('Error downloading file:', error);
      throw error;
    }
  }

  /**
   * Download leadsheet PDF with proper filename formatting
   */
  async downloadLeadsheet(leadsheet: { mainFileId?: string; title: string; composer: string; id: string }): Promise<void> {
    console.log('FileViewerService.downloadLeadsheet called with:', leadsheet);

    if (!leadsheet.mainFileId) {
      console.error('No mainFileId provided');
      throw new Error('No PDF file available for this leadsheet');
    }

    try {
      // Format filename: "Title - Composer.pdf"
      const sanitizedTitle = this.sanitizeFileName(leadsheet.title);
      const sanitizedComposer = this.sanitizeFileName(leadsheet.composer);
      const fileName = `${sanitizedTitle} - ${sanitizedComposer}.pdf`;

      console.log('Generated filename:', fileName);
      console.log('Calling downloadFile with fileId:', leadsheet.mainFileId);

      // Use the existing downloadFile method with proper filename
      await this.downloadFile(leadsheet.mainFileId, fileName);
      console.log('Download completed successfully');
    } catch (error) {
      console.error('Error downloading leadsheet:', error);
      throw new Error('Failed to download leadsheet. Please try again.');
    }
  }

  /**
   * Sanitize filename to remove invalid characters
   */
  private sanitizeFileName(name: string): string {
    // Remove or replace invalid filename characters
    return name
      .replace(/[<>:"/\\|?*]/g, '') // Remove invalid characters
      .replace(/\s+/g, ' ') // Replace multiple spaces with single space
      .trim() // Remove leading/trailing spaces
      .substring(0, 100); // Limit length to prevent issues
  }

  /**
   * Open file in new window with proper configuration
   */
  private openFileInNewWindow(
    url: string,
    title: string,
    options?: FileViewerOptions
  ): Window | null {
    const windowName = options?.windowName || '_blank';
    const windowFeatures = options?.windowFeatures || this.getDefaultWindowFeatures();

    try {
      const newWindow = window.open(url, windowName, windowFeatures);

      if (!newWindow) {
        if (options?.fallbackToDownload) {
          // Fallback to download if popup was blocked
          window.location.href = url;
        } else {
          throw new Error('Popup was blocked. Please allow popups for this site.');
        }
      } else {
        // Set window title if possible
        newWindow.document.title = title;
        newWindow.focus();
      }

      return newWindow;
    } catch (error) {
      if (options?.fallbackToDownload) {
        window.location.href = url;
        return null;
      }
      throw error;
    }
  }

  /**
   * Get default window features for PDF viewer
   */
  private getDefaultWindowFeatures(): string {
    const screenWidth = window.screen.width;
    const screenHeight = window.screen.height;

    // Calculate window size (80% of screen)
    const width = Math.floor(screenWidth * 0.8);
    const height = Math.floor(screenHeight * 0.8);

    // Center the window
    const left = Math.floor((screenWidth - width) / 2);
    const top = Math.floor((screenHeight - height) / 2);

    return [
      `width=${width}`,
      `height=${height}`,
      `left=${left}`,
      `top=${top}`,
      'toolbar=yes',
      'scrollbars=yes',
      'resizable=yes',
      'menubar=yes',
      'location=yes',
      'status=yes'
    ].join(',');
  }

  /**
   * Check if browser supports PDF viewing
   */
  browserSupportsPdfViewing(): boolean {
    // Most modern browsers support PDF viewing
    // This is a basic check, can be enhanced based on requirements
    const userAgent = navigator.userAgent.toLowerCase();

    // Check for known browsers that support PDF viewing
    return (
      userAgent.includes('chrome') ||
      userAgent.includes('firefox') ||
      userAgent.includes('safari') ||
      userAgent.includes('edge')
    );
  }

  /**
   * Get appropriate viewer action text based on file type
   */
  getViewerActionText(contentType: string): string {
    if (contentType === 'application/pdf') {
      return 'View PDF';
    } else if (contentType.startsWith('image/')) {
      return 'View Image';
    } else if (contentType.startsWith('audio/')) {
      return 'Play Audio';
    } else {
      return 'Open File';
    }
  }

  /**
   * Check if file type can be viewed in browser
   */
  canViewInBrowser(contentType: string): boolean {
    const viewableTypes = [
      'application/pdf',
      'image/jpeg',
      'image/png',
      'image/gif',
      'image/webp',
      'audio/mpeg',
      'audio/wav',
      'audio/mp4',
      'text/plain'
    ];

    return viewableTypes.includes(contentType);
  }

  private handleError(error: HttpErrorResponse): Observable<never> {
    let errorMessage = 'An unexpected error occurred';

    if (error.error instanceof ErrorEvent) {
      errorMessage = `Network error: ${error.error.message}`;
    } else {
      switch (error.status) {
        case 400:
          errorMessage = 'Invalid file request';
          break;
        case 401:
          errorMessage = 'Authentication required to view this file';
          break;
        case 403:
          errorMessage = 'Access denied. You do not have permission to view this file';
          break;
        case 404:
          errorMessage = 'File not found';
          break;
        case 410:
          errorMessage = 'File access has expired';
          break;
        case 500:
          errorMessage = 'Server error. Please try again later';
          break;
        default:
          errorMessage = `Error ${error.status}: Unable to access file`;
      }
    }

    return throwError(() => new Error(errorMessage));
  }
}
