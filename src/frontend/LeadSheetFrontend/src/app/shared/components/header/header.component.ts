import { CommonModule, DOCUMENT } from '@angular/common';
import { computed, HostListener, Signal } from '@angular/core';
import { Component, Inject, OnInit, Renderer2 } from '@angular/core';
import { Router } from '@angular/router';
import { isPlatformBrowser } from '@angular/common';
import { PLATFORM_ID } from '@angular/core';
import { AuthService } from '../../../core/services/auth.service';
import { AuthUser } from '../../../core/models/auth.models';

@Component({
  selector: 'app-header',
  standalone: true,
  templateUrl: './header.component.html',
  styleUrls: ['./header.component.css'],
  imports: [CommonModule],
})
export class HeaderComponent implements OnInit {
  navigateToProfile() {
    throw new Error('Method not implemented.');
  }
  navItems = [
    { label: 'Home', path: '/' },
    { label: 'New Releases', path: '/leadsheet/new-releases' },
    { label: 'Top Sellers', path: '/leadsheet/top-sellers' },
    { label: 'Genres', path: '/leadsheet/genres' },
    { label: 'Instruments', path: '/leadsheet/instruments' },
    { label: 'Collections', path: '/leadsheet/collections' },
  ];

  isDarkMode = false; // Default to light mode
  user: Signal<AuthUser | null>;
  isContextMenuOpen = false; // Track context menu visibility
  userAvatarText = 'AV'; // Default value

  constructor(
    private renderer: Renderer2,
    @Inject(DOCUMENT) private document: Document,
    private router: Router,
    @Inject(PLATFORM_ID) private platformId: Object,
    private authService: AuthService
  ) {
    this.user = this.authService.currentUser;

    // Generate avatar text initially
    this.userAvatarText = this.generateUserAvatarText();
  }

  ngOnInit(): void {
    if (isPlatformBrowser(this.platformId)) {
      const savedTheme = localStorage.getItem('theme');
      if (savedTheme) {
        this.isDarkMode = savedTheme === 'dark';
      } else {
        this.isDarkMode = window.matchMedia(
          '(prefers-color-scheme: dark)'
        ).matches;
      }
      this.applyTheme();
    }
  }

  isAuthenticated() {
    console.info('is authenticated: ', this.authService.isAuthenticated());
    return this.authService.isAuthenticated();
  }

  toggleTheme(): void {
    this.isDarkMode = !this.isDarkMode;
    this.applyTheme();

    if (isPlatformBrowser(this.platformId)) {
      localStorage.setItem('theme', this.isDarkMode ? 'dark' : 'light');
    }
  }

  private applyTheme(): void {
    const theme = this.isDarkMode ? 'dark' : 'light';
    this.renderer.setAttribute(
      this.document.documentElement,
      'data-theme',
      theme
    );

    // add/remove dark class for Tailwind CSS compatibility
    if (this.isDarkMode) {
      this.renderer.addClass(this.document.documentElement, 'dark');
    } else {
      this.renderer.removeClass(this.document.documentElement, 'dark');
    }
  }

  navigate(path: string) {
    console.log('Navigating to:', path); // Debug log
    this.router
      .navigate([path])
      .catch((err) => console.error('Navigation error:', err));
  }

  logout(): void {
    this.authService.logout().subscribe({
      next: () => {
        console.log('Logged out successfully');
        this.router.navigate(['/auth/login']);
      },
      error: (err) => console.error('Logout error:', err),
    });
  }

  toggleContextMenu(): void {
    console.info('toggleContextMenu clicked');
    this.isContextMenuOpen = !this.isContextMenuOpen;
  }

  closeContextMenu(): void {
    this.isContextMenuOpen = false;
  }

  // Close context menu when clicking outside
  @HostListener('document:click', ['$event'])
  onClickOutside(event: MouseEvent) {
    const target = event.target as HTMLElement;
    // Check if the click is outside the user-info area and the context menu
    if (
      this.isContextMenuOpen &&
      !target.closest('.user-info') &&
      !target.closest('.context-menu')
    ) {
      this.isContextMenuOpen = false;
    }
  }

  generateUserAvatarText(): string {
    const currentUser = this.user(); // Access the signal's value

    if (!currentUser) {
      return '??'; // No user logged in
    }

    // Prioritize fullName
    if (currentUser.fullName) {
      const nameParts = currentUser.fullName
        .split(' ')
        .filter((part) => part.length > 0);
      if (nameParts.length > 1) {
        return (
          nameParts[0].charAt(0) + nameParts[nameParts.length - 1].charAt(0)
        ).toUpperCase();
      } else if (nameParts.length === 1) {
        // If only one name part (e.g., just a first name or last name)
        return nameParts[0].substring(0, 2).toUpperCase();
      }
    }

    // Fallback to userName if fullName is missing or doesn't yield 2 chars
    if (currentUser.userName) {
      return currentUser.userName.substring(0, 2).toUpperCase();
    }

    // Fallback to email if both fullName and userName are missing
    if (currentUser.email) {
      // Take the first two characters of the email's local part
      return currentUser.email.substring(0, 2).toUpperCase();
    }

    // Default fallback if no useful info is available
    return '??';
  }
}
