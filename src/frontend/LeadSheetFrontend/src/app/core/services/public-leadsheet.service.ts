import { Injectable } from '@angular/core';
import { Observable, throwError } from 'rxjs';
import { catchError, map, tap } from 'rxjs/operators';
import {
  PublicLeadSheetsApiClient,
  PaginatedResultOfLeadSheetDto,
  LeadSheetDto,
  DifficultyLevel
} from '../../api/public-leadsheet-client';

@Injectable({
  providedIn: 'root'
})
export class PublicLeadsheetService {

  constructor(
    private publicLeadsheetApiClient: PublicLeadSheetsApiClient
  ) {}

  /**
   * Get public catalog of leadsheets with filtering, sorting, and pagination
   */
  getPublicCatalog(
    page: number = 1,
    pageSize: number = 20,
    search?: string,
    genre?: string,
    composer?: string,
    difficulty?: DifficultyLevel,
    minPrice?: number,
    maxPrice?: number,
    sortBy?: string,
    sortOrder?: string
  ): Observable<PaginatedResultOfLeadSheetDto> {
    return this.publicLeadsheetApiClient.getPublicCatalog(
      page,
      pageSize,
      search,
      genre,
      composer,
      difficulty,
      minPrice,
      maxPrice,
      sortBy,
      sortOrder
    ).pipe(
      tap((response) => {
        console.log('Public catalog response:', response);
      }),
      catchError((error) => {
        console.error('Error fetching public catalog:', error);
        return throwError(() => new Error('Failed to load sheet music catalog. Please try again.'));
      })
    );
  }

  /**
   * Get public leadsheet details by ID
   */
  getPublicLeadSheet(id: string): Observable<LeadSheetDto> {
    return this.publicLeadsheetApiClient.getPublicLeadSheet(id).pipe(
      tap((response) => {
        console.log('Public leadsheet detail:', response);
      }),
      catchError((error) => {
        console.error('Error fetching leadsheet details:', error);
        let errorMessage = 'Failed to load sheet music details. ';
        if (error.status === 404) {
          errorMessage += 'Sheet music not found.';
        } else {
          errorMessage += 'Please try again.';
        }
        return throwError(() => new Error(errorMessage));
      })
    );
  }

  /**
   * Search public leadsheets
   */
  searchPublicLeadSheets(query: string): Observable<PaginatedResultOfLeadSheetDto> {
    return this.publicLeadsheetApiClient.searchPublicLeadSheets(query).pipe(
      tap((response) => {
        console.log('Search results:', response);
      }),
      catchError((error) => {
        console.error('Error searching leadsheets:', error);
        return throwError(() => new Error('Search failed. Please try again.'));
      })
    );
  }

  /**
   * Get available genres for filtering
   */
  getAvailableGenres(): Observable<string[]> {
    return this.publicLeadsheetApiClient.getAvailableGenres().pipe(
      tap((response) => {
        console.log('Available genres:', response);
      }),
      catchError((error) => {
        console.error('Error fetching genres:', error);
        return throwError(() => new Error('Failed to load genres.'));
      })
    );
  }

  /**
   * Get featured leadsheets for homepage
   */
  getFeaturedLeadSheets(): Observable<LeadSheetDto[]> {
    return this.publicLeadsheetApiClient.getFeaturedLeadSheets().pipe(
      tap((response) => {
        console.log('Featured leadsheets:', response);
      }),
      catchError((error) => {
        console.error('Error fetching featured leadsheets:', error);
        return throwError(() => new Error('Failed to load featured sheet music.'));
      })
    );
  }

  /**
   * Get difficulty levels as array for dropdowns
   */
  getDifficultyLevels(): Array<{ value: DifficultyLevel; label: string }> {
    return [
      { value: DifficultyLevel.Beginner, label: 'Beginner' },
      { value: DifficultyLevel.Intermediate, label: 'Intermediate' },
      { value: DifficultyLevel.Advanced, label: 'Advanced' },
      { value: DifficultyLevel.Professional, label: 'Professional' }
    ];
  }

  /**
   * Format price with currency symbol
   */
  formatPrice(amount: number, currencyCode: string = 'USD'): string {
    return new Intl.NumberFormat('en-US', {
      style: 'currency',
      currency: currencyCode
    }).format(amount);
  }

  /**
   * Get difficulty display label
   */
  getDifficultyLabel(difficulty: DifficultyLevel): string {
    const levels = this.getDifficultyLevels();
    const level = levels.find(l => l.value === difficulty);
    return level?.label || 'Unknown';
  }
}
