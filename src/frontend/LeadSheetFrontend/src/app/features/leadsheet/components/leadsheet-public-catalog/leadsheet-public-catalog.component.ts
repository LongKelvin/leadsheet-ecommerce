import { CommonModule } from '@angular/common';
import { Component, OnInit, OnDestroy } from '@angular/core';
import { Router } from '@angular/router';
import { ReactiveFormsModule, FormBuilder, FormGroup } from '@angular/forms';
import { Subject, takeUntil, debounceTime, distinctUntilChanged } from 'rxjs';

import { LeadSheetDto, DifficultyLevel } from '../../../../api/public-leadsheet-client';
import { PublicLeadsheetService } from '../../../../core/services/public-leadsheet.service';
import { NotificationService } from '../../../../core/services/notification.service';

@Component({
  selector: 'app-leadsheet-public-catalog',
  standalone: true,
  templateUrl: './leadsheet-public-catalog.component.html',
  styleUrls: ['./leadsheet-public-catalog.component.css'],
  imports: [
    CommonModule,
    ReactiveFormsModule
  ]
})
export class LeadsheetPublicCatalogComponent implements OnInit, OnDestroy {
  leadsheets: LeadSheetDto[] = [];
  isLoading = false;
  
  // Pagination
  currentPage = 1;
  pageSize = 20;
  totalItems = 0;
  totalPages = 0;
  
  // Filters
  searchForm: FormGroup;
  availableGenres: string[] = [];
  
  // Sorting
  sortBy = 'newest';
  sortOrder = 'desc';
  
  // Difficulty enum for template
  DifficultyLevel = DifficultyLevel;
  
  private destroy$ = new Subject<void>();

  constructor(
    private router: Router,
    private fb: FormBuilder,
    private publicLeadsheetService: PublicLeadsheetService,
    private notificationService: NotificationService
  ) {
    this.searchForm = this.fb.group({
      search: [''],
      genre: [''],
      difficulty: [''],
      minPrice: [''],
      maxPrice: ['']
    });
  }

  ngOnInit(): void {
    this.loadAvailableGenres();
    this.loadLeadsheets();
    this.setupSearchDebounce();
  }

  private setupSearchDebounce(): void {
    this.searchForm.get('search')?.valueChanges
      .pipe(
        debounceTime(300),
        distinctUntilChanged(),
        takeUntil(this.destroy$)
      )
      .subscribe(() => {
        this.currentPage = 1;
        this.loadLeadsheets();
      });
  }

  private loadAvailableGenres(): void {
    this.publicLeadsheetService.getAvailableGenres()
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (genres: string[]) => {
          this.availableGenres = genres;
        },
        error: (error: any) => {
          console.error('Error loading genres:', error);
        }
      });
  }

  loadLeadsheets(): void {
    this.isLoading = true;
    
    const formValue = this.searchForm.value;
    
    this.publicLeadsheetService.getPublicCatalog(
      this.currentPage,
      this.pageSize,
      formValue.search || undefined,
      formValue.genre || undefined,
      undefined, // composer
      formValue.difficulty || undefined,
      formValue.minPrice ? parseFloat(formValue.minPrice) : undefined,
      formValue.maxPrice ? parseFloat(formValue.maxPrice) : undefined,
      this.sortBy,
      this.sortOrder
    )
    .pipe(takeUntil(this.destroy$))
    .subscribe({
      next: (result: any) => {
        this.leadsheets = result.items || [];
        this.currentPage = result.pageNumber || 1;
        this.pageSize = result.pageSize || 20;
        this.totalItems = result.totalCount || 0;
        this.totalPages = result.totalPages || 0;
        this.isLoading = false;
      },
      error: (error: any) => {
        console.error('Error loading leadsheets:', error);
        this.notificationService.error('Failed to load leadsheets. Please try again.');
        this.isLoading = false;
      }
    });
  }

  onFilterChange(): void {
    this.currentPage = 1;
    this.loadLeadsheets();
  }

  onSortChange(sortBy: string): void {
    if (this.sortBy === sortBy) {
      this.sortOrder = this.sortOrder === 'asc' ? 'desc' : 'asc';
    } else {
      this.sortBy = sortBy;
      this.sortOrder = sortBy === 'price' ? 'asc' : 'desc';
    }
    this.loadLeadsheets();
  }

  onPageChange(page: number): void {
    if (page >= 1 && page <= this.totalPages) {
      this.currentPage = page;
      this.loadLeadsheets();
      window.scrollTo({ top: 0, behavior: 'smooth' });
    }
  }

  onViewDetail(leadsheet: LeadSheetDto): void {
    this.router.navigate(['/catalog', leadsheet.id]);
  }

  clearFilters(): void {
    this.searchForm.reset();
    this.currentPage = 1;
    this.loadLeadsheets();
  }

  getDifficultyLevels(): Array<{ value: DifficultyLevel; label: string }> {
    return this.publicLeadsheetService.getDifficultyLevels();
  }

  getPageNumbers(): number[] {
    const pages: number[] = [];
    const maxPagesToShow = 5;
    let startPage = Math.max(1, this.currentPage - Math.floor(maxPagesToShow / 2));
    let endPage = Math.min(this.totalPages, startPage + maxPagesToShow - 1);
    
    if (endPage - startPage < maxPagesToShow - 1) {
      startPage = Math.max(1, endPage - maxPagesToShow + 1);
    }
    
    for (let i = startPage; i <= endPage; i++) {
      pages.push(i);
    }
    
    return pages;
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }
}
