import { CommonModule } from '@angular/common';
import { Component, OnInit, OnDestroy } from '@angular/core';
import { Router } from '@angular/router';
import { ReactiveFormsModule, FormBuilder, FormGroup } from '@angular/forms';
import { MatTableModule } from '@angular/material/table';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatChipsModule } from '@angular/material/chips';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatMenuModule } from '@angular/material/menu';
import { MatTooltipModule } from '@angular/material/tooltip';
import { Subject, takeUntil, debounceTime, distinctUntilChanged } from 'rxjs';

import { LeadsheetService } from '../../../../core/services/leadsheet.service';
import { LeadSheetDto } from '../../../../core/models/leadsheet.models';
import { LeadSheetStatus, Genre } from '../../../../core/enums/leadsheet.enums';

@Component({
  selector: 'app-leadsheet-list',
  standalone: true,
  templateUrl: './leadsheet-list.component.html',
  styleUrls: ['./leadsheet-list.component.css'],
  imports: [
    CommonModule, 
    ReactiveFormsModule,
    MatTableModule,
    MatButtonModule,
    MatIconModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatChipsModule,
    MatProgressSpinnerModule,
    MatMenuModule,
    MatTooltipModule
  ]
})
export class LeadsheetListComponent implements OnInit, OnDestroy {
  leadsheets: LeadSheetDto[] = [];
  filteredLeadsheets: LeadSheetDto[] = [];
  isLoading = false;
  searchForm: FormGroup;
  displayedColumns: string[] = ['title', 'composer', 'genre', 'status', 'price', 'actions'];
  
  // Enums for template
  LeadSheetStatus = LeadSheetStatus;
  Genre = Genre;
  
  private destroy$ = new Subject<void>();

  constructor(
    private router: Router,
    private fb: FormBuilder,
    private leadsheetService: LeadsheetService
  ) {
    this.searchForm = this.fb.group({
      search: [''],
      status: ['all']
    });
  }

  ngOnInit(): void {
    this.loadLeadsheets();
    this.setupSearch();
  }

  private loadLeadsheets(): void {
    this.isLoading = true;
    
    // Mock data for now - replace with actual API call
    setTimeout(() => {
      this.leadsheets = [
        {
          id: '1',
          title: 'Autumn Leaves',
          composer: 'Joseph Kosma',
          arranger: undefined,
          genre: Genre.Jazz,
          keySignature: 'Bb Major',
          tempo: 120,
          timeSignature: '4/4',
          difficulty: 'Intermediate',
          description: 'Classic jazz standard',
          price: 4.99,
          tags: ['jazz', 'standard'],
          status: LeadSheetStatus.Published,
          hasConfirmedFiles: true,
          createdAt: new Date('2024-01-15T10:30:00Z'),
          updatedAt: new Date('2024-01-20T15:45:00Z'),
          createdBy: 'user1',
          version: 1,
          isPublished: true,
          publishedAt: new Date('2024-01-20T15:45:00Z'),
          downloadCount: 42,
          ratingAverage: 4.8,
          ratingCount: 15
        },
        {
          id: '2',
          title: 'Blue Moon',
          composer: 'Richard Rodgers',
          arranger: undefined,
          genre: Genre.Jazz,
          keySignature: 'C Major',
          tempo: 100,
          timeSignature: '4/4',
          difficulty: 'Beginner',
          description: 'Beautiful ballad',
          price: 3.99,
          tags: ['jazz', 'ballad'],
          status: LeadSheetStatus.Draft,
          hasConfirmedFiles: false,
          createdAt: new Date('2024-02-01T09:15:00Z'),
          updatedAt: new Date('2024-02-01T09:15:00Z'),
          createdBy: 'user1',
          version: 1,
          isPublished: false,
          downloadCount: 0,
          ratingAverage: 0,
          ratingCount: 0
        }
      ];
      
      this.filteredLeadsheets = [...this.leadsheets];
      this.isLoading = false;
    }, 1000);
  }

  private setupSearch(): void {
    this.searchForm.valueChanges.subscribe(() => {
      this.applyFilters();
    });
  }

  private applyFilters(): void {
    const searchTerm = this.searchForm.get('search')?.value.toLowerCase() || '';
    const statusFilter = this.searchForm.get('status')?.value || 'all';

    this.filteredLeadsheets = this.leadsheets.filter(leadsheet => {
      const matchesSearch = leadsheet.title.toLowerCase().includes(searchTerm) ||
                           leadsheet.composer.toLowerCase().includes(searchTerm);
      const matchesStatus = statusFilter === 'all' || leadsheet.status === statusFilter;
      
      return matchesSearch && matchesStatus;
    });
  }

  getStatusClass(status: string): string {
    switch (status) {
      case 'Draft': return 'status-draft';
      case 'Ready': return 'status-ready';
      case 'Published': return 'status-published';
      default: return '';
    }
  }

  getStatusIcon(status: string): string {
    switch (status) {
      case 'Draft': return '📝';
      case 'Ready': return '✅';
      case 'Published': return '🌐';
      default: return '❓';
    }
  }

  onCreateNew(): void {
    this.router.navigate(['/leadsheets/create']);
  }

  onEdit(leadsheet: LeadSheetDto): void {
    // TODO: Navigate to edit component
    console.log('Edit leadsheet:', leadsheet);
  }

  onPublish(leadsheet: LeadSheetDto): void {
    // TODO: Implement publish functionality
    console.log('Publish leadsheet:', leadsheet);
  }

  onDelete(leadsheet: LeadSheetDto): void {
    // TODO: Implement delete functionality with confirmation
    console.log('Delete leadsheet:', leadsheet);
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }
}