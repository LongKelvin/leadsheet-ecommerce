import { Injectable } from '@angular/core';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Observable, throwError } from 'rxjs';
import { catchError, map, tap } from 'rxjs/operators';
import { environment } from '../../../environments/environment';
import {
  LeadSheetsApiClient,
  PaginatedResultOfLeadSheetDto,
  CreateDraftLeadSheetDto,
  CreateDraftLeadSheetResponse,
  LeadSheetDto as ApiLeadSheetDto,
  UpdateLeadSheetDto,
  DifficultyLevel as ApiDifficultyLevel,
  LicenseType,
  LeadSheetStatus as ApiLeadSheetStatus
} from '../../api/leadsheet-client';
import {
  LeadSheetDto,
  LeadSheetMapper,
  CreateDraftLeadSheetRequest,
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

  constructor(
    private leadsheetApiClient: LeadSheetsApiClient,
    private http: HttpClient
  ) {}

  // CRUD Operations
  createDraft(request: CreateDraftLeadSheetRequest): Observable<CreateDraftLeadSheetResponse> {
    // Convert frontend request to backend DTO
    const dto = new CreateDraftLeadSheetDto({
      title: request.title,
      composerId: request.composerId, // Use the selected musician ID
      arrangerId: request.arrangerId, // Use the selected musician ID  
      lyricistId: undefined, // Not in frontend model yet
      genreId: request.genreId,
      musicalKeyId: request.musicalKeyId,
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
      map(apiDto => LeadSheetMapper.mapFromApi(apiDto)),
      tap((response) => {
        console.log('Mapped leadsheet response:', response);
      }),
      catchError((error) => {
        console.error('Error fetching leadsheet:', error);
        return throwError(() => new Error('Failed to fetch leadsheet. Please try again.'));
      })
    );
  }

  getMyLeadsheets(): Observable<LeadSheetDto[]> {
    return this.leadsheetApiClient.getMyLeadSheets().pipe(
      map((paginatedResult: PaginatedResultOfLeadSheetDto) => {
        console.log('Raw backend paginated response:', paginatedResult);
        // Extract items from PaginatedResult structure
        const items = paginatedResult.items || [];
        return items.map((dto: ApiLeadSheetDto) => LeadSheetMapper.mapFromApi(dto));
      }),
      tap((response) => {
        console.log('Successfully mapped my leadsheets response:', response);
      }),
      catchError((error) => {
        console.error('Error fetching my leadsheets - Full error object:', error);
        console.error('Error status:', error.status);
        console.error('Error message:', error.message);
        console.error('Error response:', error.error);

        // Provide more specific error messages based on status
        let errorMessage = 'Failed to fetch leadsheets. ';
        if (error.status === 401) {
          errorMessage += 'Please login to view your leadsheets.';
        } else if (error.status === 403) {
          errorMessage += 'You do not have permission to view leadsheets.';
        } else if (error.status === 404) {
          errorMessage += 'Leadsheets endpoint not found.';
        } else if (error.status === 0) {
          errorMessage += 'Cannot connect to the server. Please check if the backend services are running.';
        } else {
          errorMessage += `Server error (${error.status}). Please try again.`;
        }

        return throwError(() => new Error(errorMessage));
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
    // Convert frontend request to backend DTO
    const dto = new UpdateLeadSheetDto({
      title: request.title,
      composerId: request.composerId, // Use the selected musician ID
      arrangerId: request.arrangerId, // Use the selected musician ID
      genreId: request.genreId,
      musicalKeyId: request.musicalKeyId,
      difficulty: this.mapDifficulty(request.difficulty),
      tempo: request.tempo,
      timeSignature: request.timeSignature,
      description: request.description,
      price: request.price,
      // Add default values for fields not in frontend request
      lyricistId: undefined,
      durationSeconds: undefined,
      chordProgression: undefined,
      form: undefined,
      currency: 'USD',
      licenseType: LicenseType.Personal
    });

    return this.leadsheetApiClient.updateLeadSheet(id, dto).pipe(
      map(apiDto => LeadSheetMapper.mapFromApi(apiDto)),
      tap((response) => {
        console.log('Successfully updated leadsheet:', response);
      }),
      catchError((error) => {
        console.error('Error updating leadsheet:', error);
        return throwError(() => new Error('Failed to update leadsheet. Please try again.'));
      })
    );
  }

  deleteLeadsheet(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`)
      .pipe(catchError(this.handleError));
  }

  // Status Management
  publishLeadsheet(id: string): Observable<LeadSheetDto> {
    const url = `${this.baseUrl}/${id}/publish?publish=true`;
    return this.http.patch<LeadSheetDto>(url, null)
      .pipe(
        tap(response => {
          console.log('publishLeadsheet - Success response:', response);
        }),
        catchError(error => {
          console.error('publishLeadsheet Error - Full error object:', error);
          return this.handleError(error);
        })
      );
  }

  unpublishLeadsheet(id: string): Observable<LeadSheetDto> {
    return this.http.patch<LeadSheetDto>(`${this.baseUrl}/${id}/publish?publish=false`, null)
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
  // Note: mapGenre() removed - now using reference data IDs directly
  
  private mapDifficulty(frontendDifficulty: string): ApiDifficultyLevel {
    // Map string to enum value
    switch (frontendDifficulty.toLowerCase()) {
      case 'beginner': return ApiDifficultyLevel.Beginner;
      case 'intermediate': return ApiDifficultyLevel.Intermediate;
      case 'advanced': return ApiDifficultyLevel.Advanced;
      case 'professional': return ApiDifficultyLevel.Professional;
      default: return ApiDifficultyLevel.Beginner;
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
