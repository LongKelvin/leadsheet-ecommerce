import { Injectable } from '@angular/core';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Observable, throwError } from 'rxjs';
import { catchError, map, tap } from 'rxjs/operators';
import { environment } from '../../../environments/environment';
import { 
  LeadsheetApiClient, 
  CreateDraftLeadSheetDto, 
  CreateDraftLeadSheetResponse,
  LeadSheetDto,
  UpdateLeadSheetDto,
  Genre,
  Category,
  DifficultyLevel,
  LicenseType,
  LeadSheetStatus
} from '../../api/leadsheet-client';
import {
  CreateDraftLeadSheetRequest,
  UpdateLeadSheetRequest,
  LeadSheetFilesStatusDto,
  CreateLeadSheetWithUploadRequest
} from '../models/leadsheet.models';

@Injectable({
  providedIn: 'root'
})
export class LeadsheetService {
  private readonly baseUrl = `${environment.apiUrl}/api/leadsheets`;
  
  constructor(
    private leadsheetApiClient: LeadsheetApiClient,
    private http: HttpClient
  ) {}

  // CRUD Operations
  createDraft(request: CreateDraftLeadSheetRequest): Observable<CreateDraftLeadSheetResponse> {
    // Convert frontend request to backend DTO
    const dto = new CreateDraftLeadSheetDto({
      title: request.title,
      composer: request.composer,
      arranger: request.arranger,
      lyricist: undefined, // Not in frontend model yet
      genre: this.mapGenre(request.genre),
      category: Category.Jazz, // Default for now, will add to frontend model
      keySignature: request.keySignature,
      difficulty: this.mapDifficulty(request.difficulty),
      tempo: request.tempo,
      timeSignature: request.timeSignature || '4/4',
      durationSeconds: undefined, // Not in frontend model yet
      description: request.description,
      chordProgression: undefined, // Not in frontend model yet
      form: undefined, // Not in frontend model yet
      price: request.price,
      currency: 'USD', // Default
      licenseType: LicenseType.Personal, // Default
      copyright: undefined, // Not in frontend model yet
      publisher: undefined // Not in frontend model yet
    });

    return this.leadsheetApiClient.createDraftLeadSheet(dto).pipe(
      tap((response) => {
        console.log('Draft leadsheet created:', response);
      }),
      catchError((error) => {
        console.error('Error creating draft leadsheet:', error);
        return throwError(() => new Error('Failed to create draft leadsheet. Please try again.'));
      })
    );
  }

  createWithUpload(request: CreateLeadSheetWithUploadRequest): Observable<any> {
    return this.http.post<any>(`${this.baseUrl}/with-upload`, request)
      .pipe(catchError(this.handleError));
  }

  getLeadsheet(id: string): Observable<LeadSheetDto> {
    return this.leadsheetApiClient.getLeadSheet(id).pipe(
      tap((response) => {
        console.log('Leadsheet response:', response);
      }),
      catchError((error) => {
        console.error('Error fetching leadsheet:', error);
        return throwError(() => new Error('Failed to fetch leadsheet. Please try again.'));
      })
    );
  }

  getMyLeadsheets(): Observable<LeadSheetDto[]> {
    return this.leadsheetApiClient.getMyLeadSheets().pipe(
      tap((response) => {
        console.log('My leadsheets response:', response);
      }),
      catchError((error) => {
        console.error('Error fetching my leadsheets:', error);
        return throwError(() => new Error('Failed to fetch leadsheets. Please try again.'));
      })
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

  // Mapping methods for enum conversion
  private mapGenre(frontendGenre: string): Genre {
    // Map string to enum value
    switch (frontendGenre.toLowerCase()) {
      case 'jazz': return Genre.Jazz;
      case 'classical': return Genre.Classical;
      case 'pop': return Genre.Pop;
      case 'rock': return Genre.Rock;
      case 'blues': return Genre.Blues;
      case 'country': return Genre.Country;
      case 'folk': return Genre.Folk;
      case 'rnb': return Genre.RnB;
      case 'gospel': return Genre.Gospel;
      case 'latin': return Genre.Latin;
      case 'funk': return Genre.Funk;
      case 'fusion': return Genre.Fusion;
      case 'swing': return Genre.Swing;
      case 'bebop': return Genre.Bebop;
      case 'bigband': return Genre.BigBand;
      case 'contemporary': return Genre.Contemporary;
      case 'traditional': return Genre.Traditional;
      default: return Genre.Other;
    }
  }

  private mapDifficulty(frontendDifficulty: string): DifficultyLevel {
    // Map string to enum value
    switch (frontendDifficulty.toLowerCase()) {
      case 'beginner': return DifficultyLevel.Beginner;
      case 'intermediate': return DifficultyLevel.Intermediate;
      case 'advanced': return DifficultyLevel.Advanced;
      case 'professional': return DifficultyLevel.Professional;
      default: return DifficultyLevel.Beginner;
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