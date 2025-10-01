import { Injectable } from '@angular/core';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Observable, throwError } from 'rxjs';
import { catchError, map } from 'rxjs/operators';
import { environment } from '../../../environments/environment';
import {
  LeadSheetDto,
  CreateDraftLeadSheetRequest,
  CreateDraftLeadSheetResponse,
  UpdateLeadSheetRequest,
  LeadSheetFilesStatusDto,
  CreateLeadSheetWithUploadRequest
} from '../models/leadsheet.models';
import { LeadSheetStatus } from '../enums/leadsheet.enums';

@Injectable({
  providedIn: 'root'
})
export class LeadsheetService {
  private readonly baseUrl = `${environment.apiUrl}/api/leadsheets`;

  constructor(private http: HttpClient) {}

  // CRUD Operations
  createDraft(request: CreateDraftLeadSheetRequest): Observable<CreateDraftLeadSheetResponse> {
    return this.http.post<CreateDraftLeadSheetResponse>(`${this.baseUrl}/draft`, request)
      .pipe(catchError(this.handleError));
  }

  createWithUpload(request: CreateLeadSheetWithUploadRequest): Observable<any> {
    return this.http.post<any>(`${this.baseUrl}/with-upload`, request)
      .pipe(catchError(this.handleError));
  }

  getLeadsheet(id: string): Observable<LeadSheetDto> {
    return this.http.get<LeadSheetDto>(`${this.baseUrl}/${id}`)
      .pipe(catchError(this.handleError));
  }

  getMyLeadsheets(): Observable<LeadSheetDto[]> {
    return this.http.get<LeadSheetDto[]>(`${this.baseUrl}/my`)
      .pipe(
        map(response => {
          // Handle both direct array and wrapped response
          const data = (response as any)?.data || response;
          return Array.isArray(data) ? data : [];
        }),
        catchError(this.handleError)
      );
  }

  getAllLeadsheets(page = 1, pageSize = 20, search?: string): Observable<any> {
    let params = `?page=${page}&pageSize=${pageSize}`;
    if (search) {
      params += `&search=${encodeURIComponent(search)}`;
    }
    return this.http.get<any>(`${this.baseUrl}${params}`)
      .pipe(catchError(this.handleError));
  }

  updateLeadsheet(id: string, request: UpdateLeadSheetRequest): Observable<LeadSheetDto> {
    return this.http.put<LeadSheetDto>(`${this.baseUrl}/${id}`, request)
      .pipe(catchError(this.handleError));
  }

  deleteLeadsheet(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`)
      .pipe(catchError(this.handleError));
  }

  // Status Management
  publishLeadsheet(id: string): Observable<LeadSheetDto> {
    return this.http.patch<LeadSheetDto>(`${this.baseUrl}/${id}/publish`, { publish: true })
      .pipe(catchError(this.handleError));
  }

  unpublishLeadsheet(id: string): Observable<LeadSheetDto> {
    return this.http.patch<LeadSheetDto>(`${this.baseUrl}/${id}/publish`, { publish: false })
      .pipe(catchError(this.handleError));
  }

  // File Status
  getFileStatus(id: string): Observable<LeadSheetFilesStatusDto> {
    return this.http.get<LeadSheetFilesStatusDto>(`${this.baseUrl}/${id}/files`)
      .pipe(catchError(this.handleError));
  }

  // Utility Methods
  canPublish(leadsheet: LeadSheetDto): boolean {
    return leadsheet.status === LeadSheetStatus.Ready && leadsheet.hasConfirmedFiles;
  }

  canEdit(leadsheet: LeadSheetDto): boolean {
    return leadsheet.status === LeadSheetStatus.Draft || leadsheet.status === LeadSheetStatus.Ready;
  }

  getStatusIcon(status: LeadSheetStatus): string {
    switch (status) {
      case LeadSheetStatus.Draft: return 'edit';
      case LeadSheetStatus.Ready: return 'check_circle';
      case LeadSheetStatus.Published: return 'public';
      case LeadSheetStatus.Archived: return 'archive';
      default: return 'help';
    }
  }

  getStatusColor(status: LeadSheetStatus): 'primary' | 'accent' | 'warn' | '' {
    switch (status) {
      case LeadSheetStatus.Draft: return 'warn';
      case LeadSheetStatus.Ready: return 'accent';
      case LeadSheetStatus.Published: return 'primary';
      case LeadSheetStatus.Archived: return '';
      default: return '';
    }
  }

  private handleError(error: HttpErrorResponse): Observable<never> {
    let errorMessage = 'An unexpected error occurred';
    
    if (error.error instanceof ErrorEvent) {
      // Client-side error
      errorMessage = `Error: ${error.error.message}`;
    } else {
      // Server-side error
      switch (error.status) {
        case 400:
          errorMessage = error.error?.message || 'Invalid request data';
          break;
        case 401:
          errorMessage = 'Authentication required';
          break;
        case 403:
          errorMessage = 'Access denied';
          break;
        case 404:
          errorMessage = 'LeadSheet not found';
          break;
        case 409:
          errorMessage = 'LeadSheet already exists';
          break;
        case 422:
          errorMessage = 'Validation failed';
          break;
        case 500:
          errorMessage = 'Server error. Please try again later';
          break;
        default:
          errorMessage = `Error: ${error.status} - ${error.statusText}`;
      }
    }
    
    return throwError(() => new Error(errorMessage));
  }
}