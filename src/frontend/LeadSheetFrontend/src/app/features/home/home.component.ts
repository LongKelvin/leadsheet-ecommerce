import { Component, OnInit, ViewChild, ElementRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { Observable, tap } from 'rxjs';
import { LeadsheetService } from '../../core/services/leadsheet.service';
import { LeadSheetDto } from '../../core/models/leadsheet.models';

@Component({
  selector: 'app-home',
  imports: [CommonModule],
  templateUrl: './home.component.html',
  styleUrl: './home.component.css'
})
export class HomeComponent implements OnInit {
  leadSheets$!: Observable<LeadSheetDto[]>;
  isLoading = true;

  // View mode and pagination
  viewMode: 'grid' | 'horizontal' = 'grid';
  currentPage = 1;
  pageSize = 12;
  totalPages = 0;
  displayedLeadSheets: LeadSheetDto[] = [];

  // Horizontal scroll navigation
  canScrollLeft = false;
  canScrollRight = false;
  @ViewChild('scrollContainer') scrollContainer!: ElementRef<HTMLDivElement>;

  constructor(
    private leadsheetService: LeadsheetService,
    private router: Router
  ) {}

  ngOnInit(): void {
    this.loadLeadSheets();
  }

  private loadLeadSheets(): void {
    this.isLoading = true;
    this.leadSheets$ = this.leadsheetService.getLeadSheets({
      page: 1,
      pageSize: 100, // Get all sheets, we'll paginate on frontend
      isPublished: true
    }).pipe(
      tap(sheets => {
        this.isLoading = false;
        this.calculatePagination(sheets);
        this.updateDisplayedLeadSheets(sheets);
      })
    );
  }

  private calculatePagination(sheets: LeadSheetDto[]): void {
    this.totalPages = Math.ceil(sheets.length / this.pageSize);
  }

  private updateDisplayedLeadSheets(sheets: LeadSheetDto[]): void {
    const startIndex = (this.currentPage - 1) * this.pageSize;
    const endIndex = startIndex + this.pageSize;
    this.displayedLeadSheets = sheets.slice(startIndex, endIndex);
  }

  setViewMode(mode: 'grid' | 'horizontal'): void {
    this.viewMode = mode;
    if (mode === 'horizontal') {
      // Reset scroll detection after view change
      setTimeout(() => this.onScroll(), 100);
    }
  }

  nextPage(): void {
    if (this.currentPage < this.totalPages) {
      this.currentPage++;
      this.leadSheets$.pipe(
        tap(sheets => this.updateDisplayedLeadSheets(sheets))
      ).subscribe();
    }
  }

  previousPage(): void {
    if (this.currentPage > 1) {
      this.currentPage--;
      this.leadSheets$.pipe(
        tap(sheets => this.updateDisplayedLeadSheets(sheets))
      ).subscribe();
    }
  }

  scrollLeft(): void {
    if (this.scrollContainer) {
      const container = this.scrollContainer.nativeElement;
      container.scrollBy({ left: -300, behavior: 'smooth' });
    }
  }

  scrollRight(): void {
    if (this.scrollContainer) {
      const container = this.scrollContainer.nativeElement;
      container.scrollBy({ left: 300, behavior: 'smooth' });
    }
  }

  onScroll(): void {
    if (this.scrollContainer) {
      const container = this.scrollContainer.nativeElement;
      this.canScrollLeft = container.scrollLeft > 0;
      this.canScrollRight = container.scrollLeft < (container.scrollWidth - container.clientWidth - 1);
    }
  }

  viewLeadSheet(id: string): void {
    this.router.navigate(['/leadsheet', id]);
  }

  getDefaultThumbnail(): string {
    return 'https://lh3.googleusercontent.com/aida-public/AB6AXuASdfbOC_tb9R_ccsk2UzIxHzp_N_Nl4wsFZxmy9aWE7FWc9_gkgPtxhIco_2fCpz1oSZu2ofeK5egC2I94YhBjRlE1UVaOyTkKB9AGZpBninyL1bLMA1X1j6u59xSOzP6osPYcX_Va6zTab8dtsReL8wCZi8nGoyXC0xpeO3N0eK1mIyONupVFT3bEetqE30tA4MQGSLKkpTGj2stlx_q126kN8olOSrlr_5bhLhQAEWFShA43K-wgOKLNKBU7VQ-47nyvsDuVZMXk';
  }

  formatPrice(price: number, currency: string): string {
    return new Intl.NumberFormat('en-US', {
      style: 'currency',
      currency: currency || 'USD'
    }).format(price);
  }
}
