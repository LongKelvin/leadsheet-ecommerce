import { CommonModule } from '@angular/common';
import { Component, OnInit } from '@angular/core';
import { Router, RouterModule } from '@angular/router';
import { ReactiveFormsModule, FormBuilder, FormGroup } from '@angular/forms';

interface LeadSheet {
  id: string;
  title: string;
  composer: string;
  genre: string;
  status: 'Draft' | 'Ready' | 'Published';
  hasConfirmedFiles: boolean;
  createdAt: Date;
  updatedAt: Date;
}

@Component({
  selector: 'app-leadsheet-list',
  standalone: true,
  templateUrl: './leadsheet-list.component.html',
  styleUrls: ['./leadsheet-list.component.css'],
  imports: [CommonModule, RouterModule, ReactiveFormsModule]
})
export class LeadsheetListComponent implements OnInit {
  leadsheets: LeadSheet[] = [];
  filteredLeadsheets: LeadSheet[] = [];
  isLoading = false;
  searchForm: FormGroup;

  constructor(
    private router: Router,
    private fb: FormBuilder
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
          genre: 'Jazz Standard',
          status: 'Published',
          hasConfirmedFiles: true,
          createdAt: new Date('2024-01-15'),
          updatedAt: new Date('2024-01-20')
        },
        {
          id: '2',
          title: 'Blue Moon',
          composer: 'Richard Rodgers',
          genre: 'Jazz Standard',
          status: 'Draft',
          hasConfirmedFiles: false,
          createdAt: new Date('2024-02-01'),
          updatedAt: new Date('2024-02-01')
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

  onEdit(leadsheet: LeadSheet): void {
    // TODO: Navigate to edit component
    console.log('Edit leadsheet:', leadsheet);
  }

  onPublish(leadsheet: LeadSheet): void {
    // TODO: Implement publish functionality
    console.log('Publish leadsheet:', leadsheet);
  }

  onDelete(leadsheet: LeadSheet): void {
    // TODO: Implement delete functionality with confirmation
    console.log('Delete leadsheet:', leadsheet);
  }
}