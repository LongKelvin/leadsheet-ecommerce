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
    // Debug logging for currency
    console.log('LeadsheetService - createDraft request:', {
      requestCurrency: request.currency,
      requestLicenseType: request.licenseType
    });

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
      currency: request.currency || 'USD', // Use request currency or default to USD
      licenseType: this.mapLicenseType(request.licenseType) || LicenseType.Personal, // Use request license type or default
      copyright: undefined, // Not in frontend model yet
      publisher: undefined // Not in frontend model yet
    });

    console.log('LeadsheetService - DTO being sent to API:', {
      dtoCurrency: dto.currency,
      dtoLicenseType: dto.licenseType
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

  getLeadSheets(options?: {
    page?: number;
    pageSize?: number;
    search?: string;
    isPublished?: boolean;
  }): Observable<LeadSheetDto[]> {
    return this.leadsheetApiClient.getLeadSheets(
      options?.page,
      options?.pageSize,
      options?.search,
      undefined, // genre
      undefined, // difficulty
      undefined, // minPrice
      undefined, // maxPrice
      options?.isPublished
    ).pipe(
      map(apiDtos => apiDtos.map(apiDto => LeadSheetMapper.mapFromApi(apiDto))),
      catchError((error) => {
        console.error('Error fetching leadsheets:', error);
        return throwError(() => new Error('Failed to fetch leadsheets. Please try again.'));
      })
    );
  }

  // getLeadsheet(id: string): Observable<LeadSheetDto> {
  //   return this.leadsheetApiClient.getLeadSheet(id).pipe(
  //     map(apiDto => LeadSheetMapper.mapFromApi(apiDto)),
  //     tap((response) => {
  //       console.log('Mapped leadsheet response:', response);
  //     }),
  //     catchError((error) => {
  //       console.error('Error fetching leadsheet:', error);
  //       return throwError(() => new Error('Failed to fetch leadsheet. Please try again.'));
  //     })
  //   );
  // }

  getLeadsheet(id: string): Observable<LeadSheetDto> {
    console.debug('[LeadSheetService] getLeadsheet called', { id });

    return this.leadsheetApiClient.getLeadSheet(id).pipe(
      tap(apiDto => {
        console.debug('[LeadSheetService] API response received', apiDto);
      }),

      map(apiDto => {
        const mapped = LeadSheetMapper.mapFromApi(apiDto);
        console.debug('[LeadSheetService] Mapped LeadSheetDto', mapped);
        return mapped;
      }),

      catchError(error => {
        console.error('[LeadSheetService] getLeadsheet failed', {
          id,
          error
        });

        return throwError(() => new Error(
          'Failed to fetch leadsheet. Please try again.'
        ));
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
    // Validate required GUID fields before sending to backend
    if (!request.composerId || !this.isValidGuid(request.composerId)) {
      return throwError(() => new Error('A valid composer must be selected.'));
    }

    if (!request.genreId || !this.isValidGuid(request.genreId)) {
      return throwError(() => new Error('A valid genre must be selected.'));
    }

    if (!request.musicalKeyId || !this.isValidGuid(request.musicalKeyId)) {
      return throwError(() => new Error('A valid musical key must be selected.'));
    }

    // Convert frontend request to backend DTO
    const dto = new UpdateLeadSheetDto({
      title: request.title?.trim() || '',
      composerId: request.composerId, // Validated GUID
      arrangerId: (request.arrangerId && this.isValidGuid(request.arrangerId)) ? request.arrangerId : undefined,
      genreId: request.genreId, // Validated GUID
      musicalKeyId: request.musicalKeyId, // Validated GUID
      difficulty: this.mapDifficulty(request.difficulty),
      tempo: request.tempo || undefined,
      timeSignature: request.timeSignature || undefined,
      description: request.description?.trim() || undefined,
      price: parseFloat(request.price?.toString() || '0'),
      // Add default values for fields not in frontend request
      lyricistId: undefined,
      durationSeconds: undefined,
      chordProgression: undefined,
      form: undefined,
      currency: 'USD',
      licenseType: LicenseType.Personal
    });

    console.log('Sending validated update DTO to backend:', dto);

    return this.leadsheetApiClient.updateLeadSheet(id, dto).pipe(
      map(apiDto => LeadSheetMapper.mapFromApi(apiDto)),
      tap((response) => {
        console.log('Successfully updated leadsheet:', response);
      }),
      catchError((error) => {
        console.error('Error updating leadsheet - Full error:', error);

        // Extract validation errors from backend response
        let errorMessage = 'Failed to update leadsheet.';
        if (error.error && error.error.errors) {
          const validationErrors = [];
          for (const [field, messages] of Object.entries(error.error.errors)) {
            if (Array.isArray(messages)) {
              validationErrors.push(`${field}: ${messages.join(', ')}`);
            }
          }
          if (validationErrors.length > 0) {
            errorMessage = `Validation errors: ${validationErrors.join('; ')}`;
          }
        } else if (error.error && error.error.message) {
          errorMessage = error.error.message;
        }

        return throwError(() => new Error(errorMessage));
      })
    );
  }

  // GUID validation helper
  private isValidGuid(guid: string): boolean {
    if (!guid || guid === '00000000-0000-0000-0000-000000000000') {
      return false;
    }
    const guidRegex = /^[0-9a-f]{8}-[0-9a-f]{4}-[1-5][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i;
    return guidRegex.test(guid);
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

  private mapDifficulty(frontendDifficulty: string | number): ApiDifficultyLevel {
    // Handle both string and number inputs
    if (typeof frontendDifficulty === 'number') {
      // Map number values directly to enum
      switch (frontendDifficulty) {
        case 1: return ApiDifficultyLevel.Beginner;
        case 2: return ApiDifficultyLevel.Intermediate;
        case 3: return ApiDifficultyLevel.Advanced;
        case 4: return ApiDifficultyLevel.Professional;
        default: return ApiDifficultyLevel.Beginner;
      }
    }

    // Handle string values (legacy support)
    switch (frontendDifficulty.toLowerCase()) {
      case 'beginner': return ApiDifficultyLevel.Beginner;
      case 'intermediate': return ApiDifficultyLevel.Intermediate;
      case 'advanced': return ApiDifficultyLevel.Advanced;
      case 'professional': return ApiDifficultyLevel.Professional;
      default: return ApiDifficultyLevel.Beginner;
    }
  }

  private mapLicenseType(frontendLicenseType?: string): LicenseType | undefined {
    if (!frontendLicenseType) {
      return undefined;
    }

    switch (frontendLicenseType.toLowerCase()) {
      case 'personal': return LicenseType.Personal;
      case 'commercial': return LicenseType.Commercial;
      case 'educational': return LicenseType.Educational;
      default: return LicenseType.Personal;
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
