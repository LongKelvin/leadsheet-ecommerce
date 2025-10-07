import { CommonModule } from '@angular/common';
import { Component, HostListener, OnInit } from '@angular/core';
import { Router, RouterOutlet, NavigationEnd } from '@angular/router';
import { filter } from 'rxjs/operators';
import { DashboardOverviewComponent } from '../dashboard-overview/dashboard-overview.component';

@Component({
  selector: 'app-leadsheet-workspace',
  standalone: true,
  templateUrl: './leadsheet-workspace.component.html',
  styleUrls: ['./leadsheet-workspace.component.css'],
  imports: [CommonModule, RouterOutlet, DashboardOverviewComponent]
})
export class LeadsheetWorkspaceComponent implements OnInit {
  isSidebarCollapsed = false;
  isCreateDropdownOpen = false;
  currentView = 'dashboard';

  constructor(private router: Router) {}

  ngOnInit(): void {
    // Set initial view based on current route
    this.updateCurrentViewFromRoute();

    // Listen to route changes to update current view
    this.router.events
      .pipe(filter(event => event instanceof NavigationEnd))
      .subscribe(() => {
        this.updateCurrentViewFromRoute();
      });

    // Initialize sidebar state for mobile
    this.initializeSidebarState();
  }

  // Mobile navigation methods
  toggleSidebar(): void {
    this.isSidebarCollapsed = !this.isSidebarCollapsed;
  }

  closeSidebar(): void {
    if (this.isMobileView()) {
      this.isSidebarCollapsed = true;
    }
  }

  private initializeSidebarState(): void {
    // Hide sidebar by default on mobile
    if (this.isMobileView()) {
      this.isSidebarCollapsed = true;
    }
  }

  private isMobileView(): boolean {
    return window.innerWidth <= 768;
  }

  // Method to be used in template
  isMobile(): boolean {
    return this.isMobileView();
  }

  @HostListener('window:resize', ['$event'])
  onResize(): void {
    this.checkScreenSize();
  }

  @HostListener('document:click', ['$event'])
  onDocumentClick(event: MouseEvent): void {
    const target = event.target as HTMLElement;
    if (!target.closest('.dropdown')) {
      this.isCreateDropdownOpen = false;
    }
  }

  private checkScreenSize(): void {
    if (window.innerWidth < 1024) {
      this.isSidebarCollapsed = true;
    }
  }

  private updateCurrentViewFromRoute(): void {
    const url = this.router.url;
    if (url.includes('/create')) {
      this.currentView = 'create';
    } else if (url.includes('/edit')) {
      this.currentView = 'edit';
    } else if (url.includes('/analytics')) {
      this.currentView = 'analytics';
    } else if (url.includes('/files')) {
      this.currentView = 'files';
    } else if (url.includes('/settings')) {
      this.currentView = 'settings';
    } else if (url.includes('/table')) {
      this.currentView = 'list-table';
    } else if (url.endsWith('/leadsheets') || url.includes('/leadsheets/list')) {
      this.currentView = 'leadsheets';
    } else if (url.match(/\/leadsheets\/[a-fA-F0-9-]+$/)) {
      // Individual leadsheet detail view
      this.currentView = 'detail';
    } else {
      this.currentView = 'dashboard';
    }
  }

  toggleCreateDropdown(): void {
    this.isCreateDropdownOpen = !this.isCreateDropdownOpen;
  }

  setActiveView(view: string): void {
    this.currentView = view;
    this.isCreateDropdownOpen = false;

    // Navigate to appropriate route
    switch (view) {
      case 'dashboard':
        this.router.navigate(['/leadsheets']);
        break;
      case 'leadsheets':
        this.router.navigate(['/leadsheets/list']);
        break;
      case 'list-table':
        this.router.navigate(['/leadsheets/list-table']);
        break;
      case 'analytics':
        this.router.navigate(['/leadsheets/analytics']);
        break;
      case 'files':
        this.router.navigate(['/leadsheets/files']);
        break;
      case 'settings':
        this.router.navigate(['/leadsheets/settings']);
        break;
    }
  }

  getPageTitle(): string {
    switch (this.currentView) {
      case 'dashboard':
        return 'Dashboard';
      case 'leadsheets':
        return 'My LeadSheets';
      case 'table':
        return 'LeadSheets Table View';
      case 'analytics':
        return 'Analytics & Reports';
      case 'files':
        return 'File Manager';
      case 'settings':
        return 'Settings';
      case 'create':
        return 'Create New LeadSheet';
      case 'edit':
        return 'Edit LeadSheet';
      case 'detail':
        return 'LeadSheet Details';
      default:
        return 'LeadSheet Studio';
    }
  }

  getPageSubtitle(): string {
    switch (this.currentView) {
      case 'dashboard':
        return 'Overview of your leadsheet portfolio and recent activity';
      case 'leadsheets':
        return 'Manage and organize your musical leadsheets';
      case 'analytics':
        return 'Track performance, downloads, and revenue insights';
      case 'files':
        return 'Organize and manage your uploaded files';
      case 'settings':
        return 'Configure your workspace preferences';
      case 'create':
        return 'Create a new leadsheet from scratch';
      case 'edit':
        return 'Modify your leadsheet details and content';
      case 'detail':
        return 'View leadsheet information and manage files';
      default:
        return '';
    }
  }

  // Action methods
  onCreateLeadsheet(): void {
    this.isCreateDropdownOpen = false;
    this.router.navigate(['/leadsheets/create']);
  }

  onCreateFromTemplate(): void {
    this.isCreateDropdownOpen = false;
    // TODO: Implement template creation
    console.log('Create from template clicked');
  }

  onCreateCollection(): void {
    this.isCreateDropdownOpen = false;
    // TODO: Implement collection creation
    console.log('Create collection clicked');
  }

  onImport(): void {
    // TODO: Implement import functionality
    console.log('Import clicked');
  }

  get showDashboardOverview(): boolean {
    return this.currentView === 'dashboard';
  }

  get showRouterOutlet(): boolean {
    return this.currentView === 'leadsheets' ||
           this.currentView === 'list-table' ||
           this.currentView === 'create' ||
           this.currentView === 'edit' ||
           this.currentView === 'detail';
  }

  // View switching methods for leadsheets
  isLeadsheetsView(): boolean {
    return this.currentView === 'leadsheets' || this.currentView === 'list-table';
  }

  isCardView(): boolean {
    return this.currentView === 'leadsheets';
  }

  isTableView(): boolean {
    return this.currentView === 'list-table';
  }

  switchToCardView(): void {
    this.router.navigate(['/leadsheets']);
  }

  switchToTableView(): void {
    this.router.navigate(['/leadsheets/list-table']);
  }
}
